using TownOfUs.Modules;
using MiraAPI.MeetingAbilities;

using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.MeetingAbilities.Classic.Crewmate.Power;

public class JudgeRunoffButton : MeetingActionButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.JudgeStart");

    public override float Cooldown => 0.0001f;

    public override float InitialCooldown => 0.0001f;

    public override int MaxUses => 0;

    public override LoadableAsset<Sprite> Sprite =>
        TouAssets.ProsecuteMeetingSprite;

    public override bool HideUponWrapUp => true;
    public override bool DisableUponVoting => true;
    public override Color TextOutlineColor => TownOfUsColors.Judge;

    public override bool DisableUponUse => false;
    public override bool Enabled(RoleBehaviour? role) => role is LilWindJudgeRole && !JudgeMeeting.UsedThisGame;
    public override bool CanUse() => base.CanUse() && JudgeMeeting.CanPick && JudgeMeeting.Picks.Count == 2 &&
                                     JudgeMeeting.Picks.All(JudgeMeeting.Candidate);
    protected override void OnClick()
    {
        if (CanUse()) JudgeMeeting.Request();
    }
}