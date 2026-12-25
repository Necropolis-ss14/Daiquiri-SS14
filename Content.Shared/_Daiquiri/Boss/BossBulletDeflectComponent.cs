using Robust.Shared.GameStates;

namespace Content.Shared._Daiquiri.Boss;

[RegisterComponent, NetworkedComponent]
public sealed partial class BossBulletDeflectComponent : Component
{
    /// <summary>
    /// Когда действие купола закончится.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan ExpireTime;

    /// <summary>
    /// Радиус, в котором пули начинают огибать босса.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Radius = 3.5f;

    /// <summary>
    /// Сила искривления траектории (чем выше, тем круче пули заворачивают вокруг босса).
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float DeflectStrength = 22f;

    /// <summary>
    /// Длительность щита в секундах.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Duration = 8f;

    /// <summary>
    /// Был ли на боссе PointLight до включения щита (чтобы не удалить родной свет).
    /// </summary>
    [ViewVariables]
    public bool AddedLight;
}
