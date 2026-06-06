// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Sunset.Spy.Components;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;

namespace Content.Server._Sunset.Spy.Systems;

/// <summary>
/// НОВОЕ (саботаж Spy). Держит зарядную машину (генератор гравитации) выключенной заданное время,
/// не давая включить её вручную, после чего снова включает. Машина не разрушается.
/// Реализация: каждый тик принудительно выставляет SwitchedOn = false (даже если игрок успел
/// нажать «включить» в UI), за счёт чего заряд стекает и гравитация остаётся отключённой.
/// По истечении таймера SwitchedOn возвращается в true и компонент снимается.
/// </summary>
public sealed class SpyMachineLockoutSystem : EntitySystem
{
    [Dependency] private readonly PowerChargeSystem _powerCharge = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<SpyMachineLockoutComponent, PowerChargeComponent>();
        while (query.MoveNext(out var uid, out var lockout, out var charge))
        {
            lockout.Remaining -= frameTime;

            if (lockout.Remaining > 0f)
            {
                // Удерживаем машину выключенной всё время блокировки.
                if (charge.SwitchedOn)
                    _powerCharge.SetSwitchedOn(uid, charge, false);
                continue;
            }

            // Блокировка истекла — снова включаем машину и снимаем компонент.
            _powerCharge.SetSwitchedOn(uid, charge, true);
            RemComp<SpyMachineLockoutComponent>(uid);
        }
    }
}
