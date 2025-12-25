using AircraftStates;
using HarmonyLib;
using SeaPower;
using System.Linq;
using UnityEngine;

namespace BetterAirCombat
{
    [HarmonyPatch(typeof(Aligning), "onFixedUpdate")]
    public class IndirectAlignment
    {
        private const float BUFFER_ANGLE = 2;

        public static void Postfix(Aligning __instance)
        {
            if (__instance._aircraft._alignmentTasks.Count > 0
                && __instance._aircraft.CommandPosition != null
                && __instance._aircraft._alignmentTasks.All(x =>
                    x._isGuidingWeapon && x._ap._guidanceType != AmmunitionParameters.GuidanceType.LaserHoming)
                && (__instance._aircraft.StateMachine.CurrentState is EngageAirContact
                    || __instance._aircraft.StateMachine.CurrentState is EngageSurfaceContact))
            {
                var aircraftPosition = __instance._aircraft.getUnityPosition();
                var guidanceData = __instance._aircraft._alignmentTasks.Select(x =>
                {
                    if (x._isGuidingWeapon)
                    {
                        x._guidedWeapon.ConnectionLost.Value = false;
                        x._guidedWeapon._lostGuidanceTime = float.MaxValue;
                    }

                    if (x._guidedWeapon._guidingRadarSystem != null)
                    {
                        return new SensorData
                        {
                            HorizontalViewArc = x._guidedWeapon._guidingRadarSystem._horizontalViewArc,
                            VerticalViewArc = x._guidedWeapon._guidingRadarSystem._verticalViewArc,
                            TargetPos = x._targetPosition - aircraftPosition
                        };
                    }
                    else if (x._ap._guidanceType == AmmunitionParameters.GuidanceType.LaserHoming)
                    {
                        var seeker = ((SeaPower.LaserSeeker)x._guidedWeapon._seeker).GuidingDesignator;
                        return new SensorData
                        {
                            HorizontalViewArc = seeker.Value._horizontalViewArc,
                            VerticalViewArc = seeker.Value._verticalViewArc,
                            TargetPos = x._targetPosition - aircraftPosition
                        };
                    }
                    else
                    {
                        return new SensorData
                        {
                            HorizontalViewArc = new Vector2(-180, 180),
                            VerticalViewArc = new Vector2(-180, 180),
                            TargetPos = x._targetPosition - aircraftPosition
                        };
                    }
                });
                Vector3 desiredDestination =
                    Utils.longLatToLocalV3((GeoPosition)__instance._aircraft.CommandPosition,
                        Globals._currentCenterTile) - aircraftPosition;
                float maxDeflectionAngle = 0f;
                var flatGoal = new Vector2(desiredDestination.x, desiredDestination.z);
                foreach (var guidance in guidanceData)
                {
                    var flatTargetVector = new Vector2(guidance.TargetPos.x, guidance.TargetPos.z);
                    var angle = Vector2.SignedAngle(flatGoal, flatTargetVector);
                    if (angle > 0 &&
                        angle > guidance.HorizontalViewArc.y) //Want to turn left from target, positive angle
                    {
                        var deflectionAngle = angle - guidance.HorizontalViewArc.y + BUFFER_ANGLE;
                        if (Mathf.Abs(deflectionAngle) > Mathf.Abs(maxDeflectionAngle))
                        {
                            maxDeflectionAngle = deflectionAngle;
                        }
                    }
                    else if (angle < 0 &&
                             angle < guidance.HorizontalViewArc.x) //Want to turn right from target, negative angle
                    {
                        var deflectionAngle = angle - guidance.HorizontalViewArc.x - BUFFER_ANGLE;
                        if (Mathf.Abs(deflectionAngle) > Mathf.Abs(maxDeflectionAngle))
                        {
                            maxDeflectionAngle = deflectionAngle;
                        }
                    }
                }


                Vector2 heading;
                if (maxDeflectionAngle != 0f)
                {
                    heading = Rotate(flatGoal, maxDeflectionAngle);
                }
                else
                {
                    heading = flatGoal;
                }

                heading = Vector2.Lerp(
                    new Vector2(__instance._aircraft.transform.forward.x, __instance._aircraft.transform.forward.z) *
                    heading.magnitude,
                    heading, .3f);

                __instance._aircraft.Motioncontroller.CommandPosition = new Vector3(heading.x + aircraftPosition.x,
                    __instance._aircraft.Motioncontroller.CommandPosition.y, heading.y + aircraftPosition.z);
            }
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            var delta = degrees * Mathf.PI / 180;
            return new Vector2(
                v.x * Mathf.Cos(delta) - v.y * Mathf.Sin(delta),
                v.x * Mathf.Sin(delta) + v.y * Mathf.Cos(delta)
            );
        }

        private struct SensorData
        {
            public Vector2 HorizontalViewArc;
            public Vector2 VerticalViewArc;
            public Vector3 TargetPos;
        }
    }
}