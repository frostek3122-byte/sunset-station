// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server._Sunset.Parallel;
using Content.Server._Sunset.Parallel.Commands;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Threading;

namespace Content.IntegrationTests.Tests._Sunset;

/// <summary>
/// Проверяет прототип командной очереди:
///   1. Параллельная фаза считает целевые координаты и кладёт MoveEntityCommand
///      в CommandBuffer, ничего не меняя в мире.
///   2. ParallelCommandSystem.RunAndApply применяет команды в главном потоке.
///   3. Результат параллельного и последовательного (sunset.parallel.disable)
///      путей совпадает — это проверка детерминизма / отсутствия гонок.
/// </summary>
[TestFixture]
[TestOf(typeof(CommandBuffer))]
[TestOf(typeof(ParallelCommandSystem))]
public sealed class ParallelCommandBufferTest
{
    private const int EntityCount = 256;

    /// <summary>
    /// Параллельная задача. ЧИСТАЯ: читает только свой индекс и общие read-only
    /// поля, пишет исключительно в buffer.Add(index, ...). Никаких обращений к
    /// EntityManager/событиям/трансформам здесь нет.
    /// </summary>
    private sealed class MoveJob : IParallelRobustJob
    {
        public int BatchSize => 16;

        public EntityUid[] Entities = default!;
        public EntityUid MapUid;
        public CommandBuffer Buffer = default!;

        public void Execute(int index)
        {
            // Детерминированная функция от индекса: целимся в (index, 0).
            var target = new EntityCoordinates(MapUid, new Vector2(index, 0f));
            Buffer.Add(index, new MoveEntityCommand(Entities[index], target));
        }
    }

    [Test]
    public async Task MoveEntitiesViaCommandBuffer()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;

        var entMan = server.ResolveDependency<IEntityManager>();
        var sysMan = server.ResolveDependency<IEntitySystemManager>();
        var cfg = server.ResolveDependency<IConfigurationManager>();

        var map = await pair.CreateTestMap();

        var entities = new EntityUid[EntityCount];
        var buffer = new CommandBuffer();

        // --- Прогон №1: параллельный путь ---
        await server.WaitAssertion(() =>
        {
            cfg.SetCVar(CCVars.SunsetParallelDisable, false);

            var sys = sysMan.GetEntitySystem<ParallelCommandSystem>();
            var xform = entMan.System<SharedTransformSystem>();

            for (var i = 0; i < EntityCount; i++)
                entities[i] = entMan.SpawnEntity(null, map.MapCoords);

            buffer.Reset(EntityCount);
            var job = new MoveJob { Entities = entities, MapUid = map.MapUid, Buffer = buffer };

            sys.RunAndApply(job, EntityCount, buffer);

            Assert.That(buffer.CountCommands(), Is.EqualTo(EntityCount));

            Assert.Multiple(() =>
            {
                for (var i = 0; i < EntityCount; i++)
                {
                    // Карта в начале координат, поэтому world-позиция == заданному локальному сдвигу.
                    var pos = xform.GetWorldPosition(entities[i]);
                    Assert.That(pos, Is.EqualTo(new Vector2(i, 0f)), $"entity {i} not moved by parallel pass");
                }
            });
        });

        // --- Прогон №2: последовательный путь, тот же расчёт, должно совпасть ---
        await server.WaitAssertion(() =>
        {
            cfg.SetCVar(CCVars.SunsetParallelDisable, true);

            var sys = sysMan.GetEntitySystem<ParallelCommandSystem>();
            var xform = entMan.System<SharedTransformSystem>();

            // Сдвинем всех в одну точку, чтобы проверить, что применение реально сработало.
            foreach (var ent in entities)
                xform.SetCoordinates(ent, new EntityCoordinates(map.MapUid, Vector2.Zero));

            buffer.Reset(EntityCount);
            var job = new MoveJob { Entities = entities, MapUid = map.MapUid, Buffer = buffer };

            sys.RunAndApply(job, EntityCount, buffer);

            Assert.Multiple(() =>
            {
                for (var i = 0; i < EntityCount; i++)
                {
                    var pos = xform.GetWorldPosition(entities[i]);
                    Assert.That(pos, Is.EqualTo(new Vector2(i, 0f)), $"entity {i} mismatch between serial and parallel");
                }
            });

            cfg.SetCVar(CCVars.SunsetParallelDisable, false);
        });

        await pair.CleanReturnAsync();
    }
}
