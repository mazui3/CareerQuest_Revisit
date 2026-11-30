using System;
using CareerQuest;

internal static partial class Regression
{
    private static PlayerActionRuntime Actions()
    {
        var actions = new PlayerActionRuntime();
        actions.Register(AbilityId.Sneeze, new ActionDefinition(0.65f, 0.5f, 1, ActionMovementRequirement.Stationary));
        actions.Register(AbilityId.Wave, new ActionDefinition(0.65f, 0.5f, 1, ActionMovementRequirement.Stationary));
        actions.Register(AbilityId.Dash, new ActionDefinition(0.8f, 0, 2, ActionMovementRequirement.Moving));
        return actions;
    }

    private static void CheckActions()
    {
        var actions = Actions();
        var stationary = new ActionContext(true, true, false, false);
        var moving = new ActionContext(true, true, false, true);
        Check(!actions.TryPerform(AbilityId.Sneeze, stationary, 0), "an unlocked action still needs level activation");
        foreach (AbilityId id in Enum.GetValues(typeof(AbilityId))) actions.SetEnabled(id, true);
        Check(!actions.TryPerform(AbilityId.Sneeze, new ActionContext(true, false, false, false), 0), "activation cannot bypass the learned-skill model");
        Check(!actions.TryPerform(AbilityId.Sneeze, new ActionContext(false, true, false, false), 0), "dialogue/input locks reject new actions");
        Check(!actions.TryPerform(AbilityId.Sneeze, new ActionContext(true, true, true, false), 0), "hit blocking rejects new actions");
        Check(!actions.TryPerform(AbilityId.Sneeze, moving, 0) && !actions.TryPerform(AbilityId.Dash, stationary, 0), "action-specific movement requirements are enforced");
        Check(!actions.TryPerform(AbilityId.Sneeze, new ActionContext(false, false, true, true), 0, true), "tutorial movement bypass does not bypass input, unlock or hit gates");

        int starts = 0, effects = 0, ends = 0;
        actions.Started += _ => starts++;
        actions.Effect += _ => effects++;
        actions.Finished += (_, reason) => ends++;
        Check(actions.TryPerform(AbilityId.Sneeze, moving, 0, true), "tutorials can demonstrate a stationary action despite held movement input");
        Check(starts == 1 && effects == 0 && actions.BlocksMovement && actions.BlocksJump, "accepted action reserves one execution and owns locomotion restrictions");
        Check(!actions.TryPerform(AbilityId.Sneeze, stationary, 0) && !actions.TryPerform(AbilityId.Wave, stationary, 0), "repeated input and competing actions cannot overlap");
        actions.Tick(0.49f);
        Check(effects == 0, "action effects wait for their configured effect point");
        // No input context is consulted while ticking an accepted action: tutorial dialogue may open now.
        actions.Tick(0.5f); actions.Tick(0.6f);
        Check(effects == 1 && actions.IsPerforming, "accepted effects execute once even while dialogue could be locking new input");
        actions.Tick(0.65f);
        Check(ends == 1 && !actions.IsPerforming && !actions.BlocksMovement && !actions.BlocksJump,
            "execution releases movement before its cooldown is over");
        Check(!actions.CanPerform(AbilityId.Sneeze, stationary, 0.65f) && Near(actions.CooldownRemaining(AbilityId.Sneeze, 0.65f), 0.35f), "same-action cooldown remains after execution ends");
        Check(actions.TryPerform(AbilityId.Wave, stationary, 0.65f), "another action can run while the previous action cools down");
        actions.Tick(2);
        Check(effects == 2 && ends == 2, "a long frame crossing effect and finish still applies the effect exactly once");
        Check(actions.TryPerform(AbilityId.Dash, moving, 2) && effects == 3, "dash applies its impulse at acceptance with zero effect delay");
        actions.Tick(2.81f);
        Check(!actions.IsPerforming && !actions.CanPerform(AbilityId.Dash, moving, 2.81f), "dash ends by duration without waiting for any collision");
        Check(actions.CanPerform(AbilityId.Dash, moving, 4), "dash cooldown expires independently of its execution");
        var flight = Actions();
        flight.SetEnabled(AbilityId.Dash, true);
        flight.TryPerform(AbilityId.Dash, stationary, 0, true);
        flight.Tick(3, false);
        Check(flight.IsPerforming && flight.BlocksMovement,
            "airborne dash stays active past its duration until landing");
        flight.Cancel(ActionEndReason.Completed);
        Check(!flight.IsPerforming && !flight.BlocksMovement,
            "landing completes airborne dash and releases movement");
        actions.TryPerform(AbilityId.Dash, moving, 4);
        actions.Cancel(ActionEndReason.Collision);
        Check(!actions.IsPerforming && Near(actions.CooldownRemaining(AbilityId.Dash, 4.1f), 1.9f), "collision ends dash early without refunding cooldown");

        var cancelled = Actions();
        cancelled.SetEnabled(AbilityId.Wave, true);
        int cancelledEffects = 0, cancelledEnds = 0;
        cancelled.Effect += _ => cancelledEffects++;
        cancelled.Finished += (_, reason) => { if (reason == ActionEndReason.Cancelled) cancelledEnds++; };
        cancelled.TryPerform(AbilityId.Wave, stationary, 0);
        cancelled.SetEnabled(AbilityId.Wave, false);
        cancelled.Tick(10); cancelled.Cancel();
        Check(cancelledEffects == 0 && cancelledEnds == 1, "deactivating an action cancels delayed effects and cleans up once");
        cancelled.SetEnabled(AbilityId.Wave, true);
        cancelled.TryPerform(AbilityId.Wave, stationary, 10);
        cancelled.Reset(); cancelled.Tick(20);
        Check(cancelledEffects == 0 && cancelledEnds == 2 && Near(cancelled.CooldownRemaining(AbilityId.Wave, 10), 0), "actor reset cancels effects and clears cooldowns");
        Check(!cancelled.TryPerform(AbilityId.Wave, stationary, 20), "actor reset also clears per-level action availability");
        cancelled.SetEnabled(AbilityId.Wave, true);
        cancelled.TryPerform(AbilityId.Wave, stationary, 20);
        cancelled.Reset(false);
        Check(!cancelled.IsPerforming && cancelled.CanPerform(AbilityId.Wave, stationary, 20),
            "temporary actor disable clears execution/cooldown while preserving level activation");

        var reentrant = Actions();
        reentrant.SetEnabled(AbilityId.Sneeze, true); reentrant.SetEnabled(AbilityId.Wave, true);
        reentrant.Effect += execution =>
        {
            if (execution.Id != AbilityId.Sneeze) return;
            reentrant.Cancel();
            reentrant.TryPerform(AbilityId.Wave, stationary, 10);
        };
        reentrant.TryPerform(AbilityId.Sneeze, stationary, 0);
        reentrant.Tick(10);
        Check(reentrant.Current != null && reentrant.Current.Id == AbilityId.Wave && !reentrant.Current.EffectApplied,
            "an effect callback can replace an action without the old tick ending the replacement");
        var startCancellation = Actions();
        startCancellation.SetEnabled(AbilityId.Dash, true);
        int prematureEffects = 0;
        startCancellation.Started += _ => startCancellation.Cancel();
        startCancellation.Effect += _ => prematureEffects++;
        startCancellation.TryPerform(AbilityId.Dash, moving, 0);
        Check(prematureEffects == 0 && !startCancellation.IsPerforming, "cancellation during startup prevents even zero-delay effects");

        var instant = new PlayerActionRuntime();
        instant.Register(AbilityId.Sneeze, new ActionDefinition(0, 2, 1, ActionMovementRequirement.Any, false, false));
        instant.SetEnabled(AbilityId.Sneeze, true);
        int instantEffects = 0, instantEnds = 0;
        instant.Effect += _ => instantEffects++;
        instant.Finished += (_, reason) => instantEnds++;
        instant.TryPerform(AbilityId.Sneeze, stationary, 0); instant.Tick(1);
        Check(instantEffects == 1 && instantEnds == 1 && !instant.IsPerforming, "zero-duration actions clamp the effect point and finish exactly once");
        var invalid = new ActionDefinition(float.NaN, float.PositiveInfinity, -1, ActionMovementRequirement.Any);
        Check(Near(invalid.Duration, 0) && Near(invalid.EffectDelay, 0) && Near(invalid.Cooldown, 0), "invalid action timings normalize to finite nonnegative values");
        var otherActor = Actions();
        otherActor.SetEnabled(AbilityId.Dash, true);
        Check(otherActor.CanPerform(AbilityId.Dash, moving, 0), "action execution and cooldown belong to one actor, never a shared asset/model");
    }
}
