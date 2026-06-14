// SPDX-FileCopyrightText: 2025 GoobBot <uristmchands@proton.me>
// SPDX-FileCopyrightText: 2025 Marcus F <199992874+thebiggestbruh@users.noreply.github.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Goobstation.Shared.Changeling.Components;

/// <summary>
///     Component responsible for Fleshmend's visual effects.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(raiseAfterAutoHandleState: true)]
public sealed partial class FleshmendEffectComponent : Component
{
    [AutoNetworkedField]
    public string EffectState = "mend_active";

    [AutoNetworkedField]
    public ResPath ResPath = new("_Goobstation/Changeling/fleshmend_visuals.rsi");

}

public enum FleshmendEffectKey : byte
{
    Key,
}
