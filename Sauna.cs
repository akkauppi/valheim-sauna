using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace ValheimSauna
{
    [BepInPlugin("fi.akkauppi.valheimsauna", "Valheim Sauna", "0.1.0")]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public sealed class SaunaPlugin : BaseUnityPlugin
    {
        private Harmony harmony;
        private Chair seat;
        private SaunaStove sessionStove;
        private float steamSeconds;
        private int sessionMinutes;
        private bool completed;
        private float nextSample;
        private float lastValidSample;
        private string lastCue;
        private float nextCue;
        private Player rigPlayer;
        private Transform leftToe;
        private Transform rightToe;

        private void Awake()
        {
            harmony = new Harmony(Info.Metadata.GUID);
            harmony.PatchAll(typeof(SaunaPlugin).Assembly);
            PrefabManager.OnVanillaPrefabsAvailable += AddPieces;
        }

        private void OnDestroy()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddPieces;
            harmony?.UnpatchSelf();
        }

        private void AddPieces()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddPieces;
            var stove = new CustomPiece("VSauna_Kiuas", "hearth", new PieceConfig
            {
                Name = "Kiuas",
                Description = "A wood-fired sauna stove. Add wood, then use Alternate Use to throw löyly.",
                PieceTable = "Hammer",
                Category = "Furniture",
                Requirements = new[] { new RequirementConfig("Stone", 15, 0, true) }
            });

            var bench = new CustomPiece("VSauna_Bench", "piece_bench01", new PieceConfig
            {
                Name = "Sauna bench",
                Description = "Set the bench 1–1.2 metres below the ceiling, with bathers’ feet above the stones.",
                PieceTable = "Hammer",
                Category = "Furniture",
                Requirements = new[] { new RequirementConfig("Wood", 6, 0, true) }
            });

            var fire = stove.PiecePrefab.GetComponentInChildren<Fireplace>();
            var chairs = bench.PiecePrefab.GetComponentsInChildren<Chair>();
            if (!fire || chairs.Length == 0)
            {
                Logger.LogError("Sauna pieces could not be registered. The hearth or bench prefab has changed.");
                return;
            }

            stove.PiecePrefab.AddComponent<SaunaStove>().Fire = fire;
            fire.m_name = "Kiuas";
            bench.PiecePrefab.AddComponent<SaunaBench>();
            bench.PiecePrefab.GetComponent<Piece>().m_comfort = 0;
            foreach (Chair chair in chairs)
                chair.m_name = "Sauna bench";

            PieceManager.Instance.AddPiece(stove);
            PieceManager.Instance.AddPiece(bench);
            Logger.LogInfo("Registered the kiuas and sauna bench.");
        }

        private void Update()
        {
            var player = Player.m_localPlayer;
            if (!player || player.IsDead())
            {
                ForgetSeat();
                return;
            }

            Transform attached = player.GetAttachPoint();
            if (!attached || !attached.GetComponentInParent<SaunaBench>())
            {
                ForgetSeat();
                return;
            }

            // Resolve the chair by attachment point. This also handles benches with multiple seats.
            if (!seat || seat.m_attachPoint != attached)
            {
                ForgetSeat();
                foreach (Chair candidate in attached.GetComponentInParent<SaunaBench>().GetComponentsInChildren<Chair>())
                {
                    if (candidate.m_attachPoint != attached) continue;
                    seat = candidate;
                    break;
                }
            }

            if (!seat || completed || Time.time < nextSample) return;
            float sampledAt = Time.time;
            nextSample = sampledAt + 0.25f;

            // Measure ceiling clearance from the seat surface, not the character animation origin.
            SaunaBench bench = seat.GetComponentInParent<SaunaBench>();
            Vector3 seatSurface = seat.transform.position;
            seatSurface.y = bench.transform.TransformPoint(0f, SaunaBench.SeatHeight, 0f).y;
            var stove = SaunaStove.FindNearby(seatSurface, sessionStove);
            if (stove != sessionStove)
            {
                sessionStove = stove;
                ResetSteam();
            }

            float clearance = CeilingClearance(seatSurface);
            float toes = ToeHeight(player, seatSurface.y);
            bool sheltered = player.InShelter();
            bool hasSteam = stove && stove.IsSteaming();
            if (!stove || !sheltered || !hasSteam)
            {
                ResetSteam();
                ShowCue(player, !stove ? "Build a kiuas within 4 m with an open path for the löyly." :
                    !sheltered ? "Shelter the bench with a roof and walls." :
                    LayoutCue(toes, stove.StoneHeight, clearance) +
                    "\nHeat the kiuas and use Alternate Use to throw löyly.");
                return;
            }

            int minutes = SaunaRules.RestedMinutes(toes - stove.StoneHeight, clearance);
            sessionMinutes = Math.Min(sessionMinutes, minutes);
            if (lastValidSample > 0f)
                steamSeconds += Mathf.Min(sampledAt - lastValidSample, 0.5f);
            lastValidSample = sampledAt;
            if (steamSeconds < SaunaRules.SessionSeconds)
            {
                ShowCue(player, LayoutCue(toes, stove.StoneHeight, clearance) +
                    $"\nStay seated for 20 seconds to earn {minutes} min Rested.");
                return;
            }

            var rested = player.GetSEMan().AddStatusEffect(SEMan.s_statusEffectRested, false);
            if (!rested) return;
            float seconds = sessionMinutes * 60f;
            if (rested.GetRemaningTime() < seconds)
            {
                rested.m_ttl = seconds;
                rested.SetDuration(0f);
            }

            completed = true;
            player.Message(MessageHud.MessageType.Center, $"Löyly complete · {sessionMinutes} min Rested");
        }

        private static float CeilingClearance(Vector3 seat)
        {
            const float offset = 0.1f;
            int buildingLayers = LayerMask.GetMask("piece", "piece_nonsolid", "Default", "static_solid");
            return Physics.Raycast(seat + Vector3.up * offset, Vector3.up, out RaycastHit hit, 3f,
                buildingLayers, QueryTriggerInteraction.Ignore)
                ? hit.distance + offset
                : float.PositiveInfinity;
        }

        private float ToeHeight(Player player, float seatHeight)
        {
            if (rigPlayer != player)
            {
                rigPlayer = player;
                var animator = player.GetComponentInChildren<Animator>();
                leftToe = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftToes) : null;
                rightToe = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightToes) : null;
                if (!leftToe || !rightToe)
                {
                    foreach (Transform bone in player.GetComponentsInChildren<Transform>())
                    {
                        if (bone.name == "LeftToeBase") leftToe = bone;
                        if (bone.name == "RightToeBase") rightToe = bone;
                    }
                }
            }

            return leftToe && rightToe ? Mathf.Min(leftToe.position.y, rightToe.position.y) : seatHeight - 0.45f;
        }

        private static string LayoutCue(float toes, float stones, float clearance)
        {
            string feet = toes >= stones
                ? "Toes reach the löyly."
                : $"Raise the bench. Toes are {Mathf.Max(1f, (stones - toes) * 100):F0} cm below the stones.";
            string ceiling = float.IsPositiveInfinity(clearance)
                ? "Add a ceiling directly over the bench."
                : $"Seat to ceiling {clearance * 100:F0} cm. Aim for 100–120 cm.";
            return feet + "\n" + ceiling;
        }

        private void ResetSteam()
        {
            steamSeconds = 0f;
            lastValidSample = 0f;
            sessionMinutes = SaunaRules.MaxMinutes;
        }

        private void ShowCue(Player player, string cue)
        {
            // Avoid repeating a cue when the seated animation moves the toe bones.
            if (lastCue != null && Time.time < nextCue) return;
            if (lastCue == cue) return;
            nextCue = Time.time + 4f;
            lastCue = cue;
            player.Message(MessageHud.MessageType.Center, cue);
        }

        private void ForgetSeat()
        {
            seat = null;
            sessionStove = null;
            ResetSteam();
            completed = false;
            lastCue = null;
        }
    }

    public sealed class SaunaBench : MonoBehaviour
    {
        internal const float SeatHeight = 0.4651f;
    }

    public sealed class SaunaStove : MonoBehaviour
    {
        private const string ThrowRpc = "VSauna_ThrowSteam";
        private static readonly int SteamUntil = "VSauna_SteamUntil".GetStableHashCode();
        private static readonly HashSet<SaunaStove> Stoves = new HashSet<SaunaStove>();

        // Unity remaps the fireplace reference when a registered prefab is instantiated.
        [SerializeField] internal Fireplace Fire;
        private ZNetView view;

        private void OnEnable() => Stoves.Add(this);
        private void OnDisable() => Stoves.Remove(this);

        internal void Register(ZNetView fireView)
        {
            view = fireView;
            if (view && view.IsValid())
                view.Register<ZDOID>(ThrowRpc, ReceiveThrow);
        }

        internal float StoneHeight => Fire.transform.TransformPoint(0f, 0.5f, 0f).y;

        internal bool IsSteaming()
        {
            return view && view.IsValid() && ZNet.instance && Fire && Fire.IsBurning() &&
                   view.GetZDO().GetLong(SteamUntil) > ZNet.instance.GetTime().Ticks;
        }

        internal static SaunaStove FindNearby(Vector3 seat, SaunaStove current)
        {
            const float radiusSquared = 4f * 4f;
            if (current && current.view && current.view.IsValid() && current.IsSteaming() &&
                (current.Fire.transform.position - seat).sqrMagnitude <= radiusSquared && current.SteamCanReach(seat))
                return current;

            SaunaStove nearest = null;
            float best = radiusSquared;
            bool bestIsSteaming = false;
            foreach (SaunaStove stove in Stoves)
            {
                if (!stove || !stove.view || !stove.view.IsValid()) continue;
                float distance = (stove.Fire.transform.position - seat).sqrMagnitude;
                if (distance > radiusSquared) continue;
                bool steaming = stove.IsSteaming();
                if (bestIsSteaming && !steaming) continue;
                if (nearest && steaming == bestIsSteaming && distance > best) continue;
                if (!stove.SteamCanReach(seat)) continue;
                nearest = stove;
                best = distance;
                bestIsSteaming = steaming;
            }
            return nearest;
        }

        private bool SteamCanReach(Vector3 seat)
        {
            Vector3 from = Fire.transform.position;
            from.y = StoneHeight + 0.25f;
            Vector3 to = seat + Vector3.up * 0.5f;
            int solidPieces = LayerMask.GetMask("piece", "Default", "static_solid");
            return !Physics.Linecast(from, to, solidPieces, QueryTriggerInteraction.Ignore);
        }

        internal bool Throw(Player player)
        {
            if (!view || !view.IsValid()) return false;
            if (!Fire.IsBurning())
            {
                player.Message(MessageHud.MessageType.Center, "Add wood to heat the kiuas first.");
                return false;
            }

            if (!player.InShelter())
            {
                player.Message(MessageHud.MessageType.Center, "Throw löyly from inside the sauna.");
                return false;
            }

            if (!view.HasOwner()) view.ClaimOwnership();
            view.InvokeRPC(ThrowRpc, player.GetZDOID());
            return true;
        }

        private void ReceiveThrow(long sender, ZDOID playerId)
        {
            if (!view.IsOwner() || !Fire.IsBurning() || !ZNet.instance) return;
            var player = ZDOMan.instance?.GetZDO(playerId);
            if (player == null || player.GetOwner() != sender ||
                player.GetPrefab() != "Player".GetStableHashCode() ||
                (player.GetPosition() - Fire.transform.position).sqrMagnitude > 4f * 4f)
                return;

            var now = ZNet.instance.GetTime();
            var zdo = view.GetZDO();
            if (zdo.GetLong(SteamUntil) - now.Ticks > TimeSpan.FromSeconds(40).Ticks) return;
            zdo.Set(SteamUntil, now.AddSeconds(45).Ticks);
        }

        [HarmonyPatch(typeof(Fireplace), "Awake")]
        private static class ConnectStove
        {
            private static void Postfix(Fireplace __instance, ZNetView ___m_nview)
            {
                var stove = __instance.GetComponentInParent<SaunaStove>();
                if (stove) stove.Register(___m_nview);
            }
        }

        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Interact))]
        private static class ThrowSteam
        {
            private static bool Prefix(Fireplace __instance, Humanoid user, bool hold, bool alt, ref bool __result)
            {
                if (!alt || !(user is Player player)) return true;
                var stove = __instance.GetComponentInParent<SaunaStove>();
                if (!stove) return true;
                __result = !hold && stove.Throw(player);
                return false;
            }
        }

        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.GetHoverText))]
        private static class ShowSteam
        {
            private static void Postfix(Fireplace __instance, ref string __result)
            {
                var stove = __instance.GetComponentInParent<SaunaStove>();
                if (!stove || string.IsNullOrEmpty(__result)) return;
                __result += "\n" + (stove.IsSteaming() ? "Löyly active" : "Alternate Use to throw löyly");
            }
        }
    }

    [HarmonyPatch(typeof(SE_Rested), "UpdateTTL")]
    internal static class ShortRest
    {
        private static bool Prefix(SE_Rested __instance)
        {
            // Preserve a longer sauna session when standing or resting next to an ordinary fire.
            if (__instance.GetRemaningTime() < 480f)
            {
                __instance.m_ttl = 480f;
                __instance.SetDuration(0f);
            }
            return false;
        }
    }
}
