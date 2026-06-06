// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Clothing.Components;
using Content.Shared.Examine;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;

namespace Content.Shared._Sunset.Spy;

/// <summary>
/// НОВОЕ. Снять одежду с <see cref="SpyOwnerOnlyClothingComponent"/> может только сам носитель.
/// Попытку снять её любым другим игроком (через меню обыска) система отменяет. Надеть поверх
/// другую одежду в тот же слот нельзя, пока эта надета (слот занят) — отдельно блокировать не нужно.
/// </summary>
public sealed class SpyOwnerOnlyClothingSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SpyOwnerOnlyClothingComponent, BeingUnequippedAttemptEvent>(OnUnequipAttempt);
        SubscribeLocalEvent<SpyOwnerOnlyClothingComponent, ExaminedEvent>(OnExamine);
    }

    private void OnUnequipAttempt(Entity<SpyOwnerOnlyClothingComponent> ent, ref BeingUnequippedAttemptEvent args)
    {
        // Учитываем только тот слот, в котором реально лежит одежда.
        if (TryComp<ClothingComponent>(ent, out var clothing) && (clothing.Slots & args.SlotFlags) == SlotFlags.NONE)
            return;

        // Снимает кто-то другой, а не сам носитель — запрещаем.
        if (args.Unequipee != args.UnEquipTarget)
        {
            args.Reason = "spy-owner-only-clothing-fail";
            args.Cancel();
        }
    }

    private void OnExamine(Entity<SpyOwnerOnlyClothingComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("spy-owner-only-clothing-examine"));
    }
}
