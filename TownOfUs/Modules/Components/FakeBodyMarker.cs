using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities.Attributes;
using UnityEngine;

namespace TownOfUs.Modules.Components;

/// <summary>
/// Marks a <see cref="DeadBody"/> planted by the Decoy. See <see cref="DeadBodyUtils"/>.
/// </summary>
[RegisterInIl2Cpp]
public sealed class FakeBodyMarker(nint cppPtr) : MonoBehaviour(cppPtr)
{
    /// <summary>
    /// Gets the time the body was planted, which a fabricated body report uses as the time of death.
    /// </summary>
    [HideFromIl2Cpp]
    public DateTime PlantedAt { get; } = DateTime.UtcNow;
}
