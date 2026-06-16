using System.Linq;
using Content.Shared.Abilities.Homelander;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;

namespace Content.Client.Abilities.Homelander;

public sealed class HomelanderShopWindow : DefaultWindow
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private readonly Label _pointsLabel;
    private readonly Label _vChargeLabel;
    private readonly Label _debugLabel;
    private readonly BoxContainer _abilitiesContainer;

    public Action<string>? OnPurchaseAbility;

    public HomelanderShopWindow()
    {
        IoCManager.InjectDependencies(this);
        Title = "Магазин способностей Хоумлендера";
        MinSize = new(400, 500);

        var mainContainer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            VerticalExpand = true,
            HorizontalExpand = true
        };

        _pointsLabel = new Label { Text = "Очки: 0" };
        _vChargeLabel = new Label { Text = "V заряд: 0/0" };
        _debugLabel = new Label { Text = "Загрузка прототипов..." };

        _abilitiesContainer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            VerticalExpand = true,
            HorizontalExpand = true
        };

        mainContainer.AddChild(_pointsLabel);
        mainContainer.AddChild(_vChargeLabel);
        mainContainer.AddChild(_debugLabel);
        mainContainer.AddChild(_abilitiesContainer);

        Contents.AddChild(mainContainer);
    }

    public void UpdateState(HomelanderShopStateMessage state)
    {
        _pointsLabel.Text = $"Очки: {state.AbilityPoints}";
        _vChargeLabel.Text = $"V заряд: {state.VCharge}/{state.MaxVCharge}";

        _abilitiesContainer.RemoveAllChildren();

        try
        {
            // Создаем способности программно вместо загрузки из прототипов
            var abilities = new List<HomelanderAbility>
            {
                new() { ID = HomelanderAbilities.SuperStrength, Name = "Super Strength", Description = "Удар с огромной силой", VCost = 20, Cost = 2, Damage = 50, Cooldown = 5, Duration = 0, Range = 2, EffectType = "melee" },
                new() { ID = HomelanderAbilities.Flight, Name = "Flight", Description = "Возможность летать", VCost = 5, Cost = 3, Damage = 0, Cooldown = 0, Duration = 30, Range = 0, EffectType = "movement" },
                new() { ID = HomelanderAbilities.HeatVision, Name = "Heat Vision", Description = "Лазерные лучи из глаз", VCost = 15, Cost = 2, Damage = 35, Cooldown = 3, Duration = 0, Range = 15, EffectType = "ranged" },
                new() { ID = HomelanderAbilities.XRayVision, Name = "X-Ray Vision", Description = "Видеть сквозь стены", VCost = 10, Cost = 2, Damage = 0, Cooldown = 0, Duration = 20, Range = 0, EffectType = "vision" },
                new() { ID = HomelanderAbilities.Invulnerability, Name = "Invulnerability", Description = "Временная неуязвимость", VCost = 30, Cost = 3, Damage = 0, Cooldown = 60, Duration = 10, Range = 0, EffectType = "defense" },
                new() { ID = HomelanderAbilities.SuperSpeed, Name = "Super Speed", Description = "Передвижение с огромной скоростью", VCost = 10, Cost = 2, Damage = 0, Cooldown = 0, Duration = 15, Range = 0, EffectType = "movement" },
                new() { ID = HomelanderAbilities.SuperHearing, Name = "Super Hearing", Description = "Слышать разговоры на большой дистанции", VCost = 5, Cost = 1, Damage = 0, Cooldown = 0, Duration = 60, Range = 50, EffectType = "sensory" },
                new() { ID = HomelanderAbilities.FreezeBreath, Name = "Freeze Breath", Description = "Замораживать врагов дыханием", VCost = 20, Cost = 2, Damage = 15, Cooldown = 8, Duration = 5, Range = 5, EffectType = "ranged" }
            };

            _debugLabel.Text = $"Найдено способностей: {abilities.Count}";

            foreach (var proto in abilities)
            {
                var isPurchased = state.PurchasedAbilities.Contains(proto.ID);
                var canAfford = state.AbilityPoints >= proto.Cost;

                var abilityBox = new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Horizontal,
                    Margin = new(0, 5, 0, 5)
                };

                var nameLabel = new Label { Text = proto.Name, HorizontalExpand = true };
                var costLabel = new Label { Text = $"Стоимость: {proto.Cost} очков, {proto.VCost} V", Margin = new(10, 0, 0, 0) };

                var buyButton = new Button
                {
                    Text = isPurchased ? "Куплено" : "Купить",
                    Disabled = isPurchased || !canAfford
                };

                if (!isPurchased && canAfford)
                {
                    buyButton.OnPressed += _ =>
                    {
                        OnPurchaseAbility?.Invoke(proto.ID);
                    };
                }

                abilityBox.AddChild(nameLabel);
                abilityBox.AddChild(costLabel);
                abilityBox.AddChild(buyButton);

                _abilitiesContainer.AddChild(abilityBox);
            }
        }
        catch (Exception ex)
        {
            _debugLabel.Text = $"Ошибка: {ex.Message}";
        }
    }
}
