namespace Content.Shared._Daiquiri.Boss;

// «защита от стана»: босса не сбить с ног, не оглушить и не парализовать обычными
// средствами (скользкие полы, тазеры, дубинки, вспышки). но скриптовые эффекты с флагом
// force (напр. фаза «ура, мусор!») всё равно работают
[RegisterComponent]
public sealed partial class BossStunImmunityComponent : Component
{
    // показывать ли атакующему попап, что босс не поддаётся
    [DataField]
    public bool ShowPopup = false;
}
