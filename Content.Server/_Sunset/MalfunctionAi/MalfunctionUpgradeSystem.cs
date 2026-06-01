using Content.Server.Actions;
using Content.Server.Mind;
using Content.Shared._Sunset.MalfunctionAi;
using Content.Shared._Sunset.MalfunctionAi.Components;
using Content.Shared.Objectives;
using Content.Shared.Objectives.Systems;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Server._Sunset.MalfunctionAi.Systems;

/// <summary>
/// Handles Malfunction AI upgrade purchases and UI synchronization.
/// </summary>
public sealed class MalfunctionUpgradeSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly MalfunctionAiSystem _malfunctionAi = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly SharedObjectivesSystem _objectives = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MalfunctionAIComponent, MalfunctionPurchaseUpgradeMessage>(OnPurchaseUpgrade);
        SubscribeLocalEvent<MalfunctionAIComponent, BoundUIOpenedEvent>(OnBoundUIOpened);
        SubscribeLocalEvent<MalfunctionOpenWindowEvent>(OnOpenWindow);
    }

    private void OnOpenWindow(MalfunctionOpenWindowEvent args)
    {
        if (!TryComp<MalfunctionAIComponent>(args.Performer, out var comp))
            return;

        _ui.TryToggleUi(args.Performer, MalfunctionAiUiKey.Key, args.Performer);
    }

    private void OnBoundUIOpened(EntityUid uid, MalfunctionAIComponent component, BoundUIOpenedEvent args)
    {
        UpdateUI(uid, component, args.Actor);
    }

    private void OnPurchaseUpgrade(EntityUid uid, MalfunctionAIComponent component, MalfunctionPurchaseUpgradeMessage args)
    {
        // Validate the upgrade prototype exists
        if (!_prototype.TryIndex<MalfunctionUpgradePrototype>(args.UpgradeId, out var upgrade))
        {
            _popup.PopupEntity("Invalid upgrade!", uid, uid, PopupType.MediumCaution);
            return;
        }

        // Check if already purchased
        if (component.PurchasedUpgrades.Contains(args.UpgradeId))
        {
            _popup.PopupEntity("Upgrade already purchased!", uid, uid, PopupType.MediumCaution);
            return;
        }

        // Check prerequisites
        foreach (var prereq in upgrade.Prerequisites)
        {
            if (!component.PurchasedUpgrades.Contains(prereq))
            {
                _popup.PopupEntity("Prerequisites not met!", uid, uid, PopupType.MediumCaution);
                return;
            }
        }

        // Check if enough points
        if (!_malfunctionAi.HasEnoughPoints(uid, upgrade.Cost.Float(), component))
        {
            _popup.PopupEntity("Insufficient processing points!", uid, uid, PopupType.MediumCaution);
            return;
        }

        // Deduct points
        if (!_malfunctionAi.TryDeductPoints(uid, upgrade.Cost.Float(), component))
        {
            _popup.PopupEntity("Failed to deduct points!", uid, uid, PopupType.MediumCaution);
            return;
        }

        // Mark as purchased
        component.PurchasedUpgrades.Add(args.UpgradeId);

        // Grant actions
        foreach (var action in upgrade.GrantActions)
        {
            _actions.AddAction(uid, action);
        }

        // Add components if specified
        if (upgrade.Components != null)
        {
            EntityManager.AddComponents(uid, upgrade.Components);
        }

        // Notify success
        _popup.PopupEntity($"Purchased: {upgrade.Name}", uid, uid, PopupType.Medium);

        // Update UI
        UpdateUI(uid, component, args.Actor);
    }

    private void UpdateUI(EntityUid uid, MalfunctionAIComponent component, EntityUid actor)
    {
        // Get objectives
        var objectives = new List<ObjectiveInfo>();
        if (_mind.TryGetMind(uid, out var mindId, out var mindComp))
        {
            foreach (var objective in mindComp.Objectives)
            {
                var info = _objectives.GetInfo(objective, mindId, mindComp);
                if (info != null)
                    objectives.Add(info.Value);
            }
        }

        // Convert backup cores to NetEntity
        var backupCores = new List<NetEntity>();
        foreach (var core in component.BackupCores)
        {
            backupCores.Add(GetNetEntity(core));
        }

        // Convert purchased upgrades to strings
        var purchasedUpgrades = new HashSet<string>();
        foreach (var upgrade in component.PurchasedUpgrades)
        {
            purchasedUpgrades.Add(upgrade);
        }

        var state = new MalfunctionAiBuiState(
            component.Points,
            component.SpentPoints,
            purchasedUpgrades,
            objectives,
            backupCores
        );

        _ui.SetUiState(uid, MalfunctionAiUiKey.Key, state);
    }
}
