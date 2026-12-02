using Reactor.Utilities.Attributes;
using UnityEngine;

namespace TownOfUs.Modules.Components;

/// <summary>
/// Marks a <see cref="DeadBody"/> planted by the Decoy. See <see cref="DeadBodyUtils"/>.
/// </summary>
[RegisterInIl2Cpp]
public sealed class FakeBodyMarker(nint cppPtr) : MonoBehaviour(cppPtr);
