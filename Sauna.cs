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
    [BepInPlugin("fi.akkauppi.valheimsauna", "Valheim Sauna", "0.3.0")]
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
            LoylyVisual.Release();
        }

        private void AddPieces()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddPieces;
            AddStove("VSauna_Kiuas", "hearth", "Kiuas", SaunaKind.Wood,
                "Heat the stones with wood before throwing löyly.",
                new RequirementConfig("Stone", 15, 0, true));
            AddStove("VSauna_SweatLodge", "fire_pit", "Sweat lodge fire", SaunaKind.Rough,
                "A quick, rough sauna. Add wood and shelter the bench.",
                new RequirementConfig("Stone", 5, 0, true), new RequirementConfig("Wood", 2, 0, true));
            AddStove("VSauna_SmokeKiuas", "hearth", "Savusauna kiuas", SaunaKind.Smoke,
                "Heat up a full load, let the fire die, then use Alternate Use to start airing the room.",
                new RequirementConfig("Stone", 30, 0, true), new RequirementConfig("Iron", 4, 0, true));
            AddStove("VSauna_MistKiuas", "piece_brazierfloor01", "Mistlands kiuas", SaunaKind.Mist,
                "Feed it refined eitr. Each pour sustains a long shared round of blue mist.",
                new RequirementConfig("BlackMarble", 12, 0, true), new RequirementConfig("Eitr", 5, 0, true));

            var bench = new CustomPiece("VSauna_Bench", "piece_bench01", new PieceConfig
            {
                Name = "Sauna bench",
                Description = "Set the bench 1–1.2 metres below the ceiling, with bathers’ feet above the stones.",
                PieceTable = "Hammer",
                Category = "Furniture",
                Requirements = new[] { new RequirementConfig("Wood", 6, 0, true) }
            });

            var chairs = bench.PiecePrefab.GetComponentsInChildren<Chair>();
            if (chairs.Length == 0)
            {
                Logger.LogError("The sauna bench could not be registered. The vanilla bench prefab has changed.");
                return;
            }

            bench.PiecePrefab.AddComponent<SaunaBench>();
            bench.PiecePrefab.GetComponent<Piece>().m_comfort = 0;
            foreach (Chair chair in chairs)
                chair.m_name = "Sauna bench";

            PieceManager.Instance.AddPiece(bench);
            Logger.LogInfo("Registered the sauna bench.");
        }

        private void AddStove(string id, string vanillaPrefab, string name, SaunaKind kind,
            string description, params RequirementConfig[] requirements)
        {
            var stove = new CustomPiece(id, vanillaPrefab, new PieceConfig
            {
                Name = name,
                Description = description,
                PieceTable = "Hammer",
                Category = "Furniture",
                Requirements = requirements
            });
            var fire = stove.PiecePrefab.GetComponentInChildren<Fireplace>();
            if (!fire)
            {
                Logger.LogError($"Could not find the fireplace for {name}.");
                return;
            }

            fire.m_name = name;
            switch (kind)
            {
                case SaunaKind.Smoke:
                    fire.m_startFuel = 0f;
                    fire.m_maxFuel = 4f;
                    fire.m_secPerFuel = 12f;
                    fire.m_canTurnOff = false;
                    break;
                case SaunaKind.Mist:
                    GameObject eitr = PrefabManager.Instance.GetPrefab("Eitr");
                    if (!eitr || !eitr.TryGetComponent(out ItemDrop fuel))
                    {
                        Logger.LogError("Could not register the Mistlands kiuas because refined eitr is unavailable.");
                        return;
                    }

                    fire.m_fuelItem = fuel;
                    fire.m_canRefill = true;
                    fire.m_startFuel = 0f;
                    fire.m_maxFuel = 2f;
                    fire.m_secPerFuel = 150f;
                    fire.m_canTurnOff = false;
                    break;
            }

            GameObject model = HeaterModel.Build(stove.PiecePrefab, fire, kind);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Sprite icon = RenderManager.Instance.Render(model, Quaternion.Euler(22f, 35f, 0f));
                if (icon) stove.PiecePrefab.GetComponent<Piece>().m_icon = icon;
            }
            fire.m_coverCheckOffset = HeaterModel.StoneHeight(kind) + 0.1f;
            var component = stove.PiecePrefab.AddComponent<SaunaStove>();
            component.Fire = fire;
            component.Kind = kind;
            PieceManager.Instance.AddPiece(stove);
            Logger.LogInfo($"Registered {name}.");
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
            if (!attached)
            {
                if (seat) ForgetSeat();
                return;
            }

            // An ordinary Hammer bench already supplies the seats and all three Use targets.
            // Keep recognizing the original mod bench in existing saves.
            if (!seat || seat.m_attachPoint != attached)
            {
                ForgetSeat();
                var bench = attached.GetComponentInParent<Piece>();
                if (!bench || (!bench.GetComponent<SaunaBench>() &&
                    Utils.GetPrefabName(bench.gameObject) != "piece_bench01")) return;
                foreach (var candidate in bench.GetComponentsInChildren<Chair>())
                    if (candidate.m_attachPoint == attached) { seat = candidate; break; }
            }

            if (!seat || completed || Time.time < nextSample) return;
            float sampledAt = Time.time;
            nextSample = sampledAt + 0.25f;
            Vector3 seatSurface = seat.transform.position;
            seatSurface.y = seat.GetComponentInParent<Piece>().transform.TransformPoint(0f, SaunaBench.SeatHeight, 0f).y;
            var stove = SaunaStove.FindNearby(seatSurface, sessionStove);
            if (stove != sessionStove)
            {
                sessionStove = stove;
                ResetSteam();
            }

            if (!stove) return;
            float clearance = CeilingClearance(seatSurface);
            float toes = ToeHeight(player, seatSurface.y);
            bool sheltered = player.InShelter();
            bool hasSteam = stove && stove.IsSteaming();
            if (!sheltered || !hasSteam)
            {
                ResetSteam();
                ShowCue(player, !sheltered ? "Shelter the bench with a roof and walls." :
                    LayoutCue(toes, stove.StoneHeight, clearance) +
                    "\n" + stove.ActionHint());
                return;
            }

            int minutes = SaunaRules.RestedMinutes(stove.Kind, toes - stove.StoneHeight, clearance);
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

            var effects = player.GetSEMan();
            // The hearth can grant ordinary Rested during the sauna's own countdown.
            var rested = effects.GetStatusEffect(SEMan.s_statusEffectRested) ??
                effects.AddStatusEffect(SEMan.s_statusEffectRested, false);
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
        private static readonly int SteamStarted = "VSauna_SteamStarted".GetStableHashCode();
        private static readonly int HeatStarted = "VSauna_HeatStarted".GetStableHashCode();
        private static readonly int HotUntil = "VSauna_HotUntil".GetStableHashCode();
        private static readonly int AiringUntil = "VSauna_AiringUntil".GetStableHashCode();
        private static readonly int SteamUntil = "VSauna_SteamUntil".GetStableHashCode();
        private static readonly HashSet<SaunaStove> Stoves = new HashSet<SaunaStove>();

        // Unity remaps the fireplace reference when a registered prefab is instantiated.
        [SerializeField] internal Fireplace Fire;
        [SerializeField] internal SaunaKind Kind;
        private ZNetView view;
        private long lastVisualPulse;
        private const long Second = TimeSpan.TicksPerSecond;
        private bool Available => view && view.IsValid() && ZNet.instance && Fire;

        private void OnEnable() => Stoves.Add(this);
        private void OnDisable() => Stoves.Remove(this);

        internal void Register(ZNetView fireView)
        {
            view = fireView;
            if (!view || !view.IsValid()) return;
            view.Register<ZDOID>(ThrowRpc, ReceiveThrow);
            InvokeRepeating(nameof(Tick), 0.25f, 0.25f);
        }

        private Vector3 StoneTop => Fire.transform.TransformPoint(0f, HeaterModel.StoneHeight(Kind), 0f);
        internal float StoneHeight => StoneTop.y;

        private StovePhase Phase(long now)
        {
            var state = view.GetZDO();
            return SaunaRules.Phase(Kind, Fire.IsBurning(), state.GetFloat(ZDOVars.s_fuel) > 0f,
                now, state.GetLong(HeatStarted),
                state.GetLong(HotUntil), state.GetLong(AiringUntil));
        }

        private void Tick()
        {
            if (!Available) return;
            var state = view.GetZDO();
            long now = ZNet.instance.GetTime().Ticks;

            if (view.IsOwner())
            {
                long started = state.GetLong(HeatStarted);
                if (Fire.IsBurning())
                {
                    if (started == 0)
                    {
                        state.Set(HeatStarted, now);
                        state.Set(HotUntil, 0L);
                        state.Set(AiringUntil, 0L);
                        state.Set(SteamUntil, 0L);
                    }
                    else if (Kind == SaunaKind.Smoke &&
                        state.GetLong(HotUntil) < now + (SaunaRules.StoredHeatSeconds - 5) * Second &&
                        SaunaRules.Heated(Kind, now, started))
                    {
                        state.Set(HotUntil, now + SaunaRules.StoredHeatSeconds * Second);
                    }
                }
                else if (started != 0)
                {
                    state.Set(HeatStarted, 0L);
                    state.Set(SteamUntil, 0L);
                }
            }

            long pulse = state.GetLong(SteamStarted);
            if (pulse <= lastVisualPulse) return;
            lastVisualPulse = pulse;
            if (now - pulse > 4 * Second || ZNet.instance.IsDedicated()) return;
            Vector3 position = Fire.transform.position;
            position.y = StoneHeight;
            LoylyVisual.Spawn(position, Kind);
        }

        internal bool IsSteaming()
        {
            if (!Available) return false;
            long now = ZNet.instance.GetTime().Ticks;
            return view.GetZDO().GetLong(SteamUntil) > now && Phase(now) == StovePhase.Ready;
        }

        internal string ActionHint()
        {
            if (!Available) return "";
            long now = ZNet.instance.GetTime().Ticks;
            switch (Phase(now))
            {
                case StovePhase.Cold:
                    return Kind == SaunaKind.Mist ? "Add refined eitr." :
                        Kind == SaunaKind.Smoke ? "Add at least three wood to heat the stones." : "Add wood to heat the stones.";
                case StovePhase.Heating:
                    if (!Fire.IsBurning()) return "Fuel remains, but the hearth is blocked. Clear the smoke path.";
                    return Kind == SaunaKind.Smoke && view.GetZDO().GetLong(HotUntil) > now
                        ? "Stones hot. Let the fire die before airing."
                        : "Heating stones…";
                case StovePhase.NeedsAir: return "Fire out. Alternate Use to air the sauna.";
                case StovePhase.Airing:
                    return $"Airing… {(view.GetZDO().GetLong(AiringUntil) - now + Second - 1) / Second}s";
                default: return IsSteaming() ? "Löyly active · Alternate Use for another pour"
                    : "Stones ready · Alternate Use to throw löyly";
            }
        }

        internal static SaunaStove FindNearby(Vector3 seat, SaunaStove current)
        {
            const float radiusSquared = 4f * 4f;
            if (current && current.view && current.view.IsValid() && current.IsSteaming() &&
                (current.StoneTop - seat).sqrMagnitude <= radiusSquared && current.SteamCanReach(seat))
                return current;

            SaunaStove nearest = null;
            float best = radiusSquared;
            bool bestIsSteaming = false;
            foreach (SaunaStove stove in Stoves)
            {
                if (!stove || !stove.view || !stove.view.IsValid()) continue;
                float distance = (stove.StoneTop - seat).sqrMagnitude;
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
            bool Clear(Vector3 a, Vector3 b) =>
                !Physics.Linecast(a, b, solidPieces, QueryTriggerInteraction.Ignore);
            if (Clear(from, to)) return true;
            // A raised foot deck can interrupt a diagonal even though steam can rise beside it.
            Vector3 aboveStove = new Vector3(from.x, Mathf.Max(from.y, to.y), from.z);
            return Clear(from, aboveStove) && Clear(aboveStove, to);
        }

        internal bool Throw(Player player)
        {
            if (!Available) return false;
            StovePhase phase = Phase(ZNet.instance.GetTime().Ticks);
            if (phase != StovePhase.Ready && phase != StovePhase.NeedsAir)
            {
                player.Message(MessageHud.MessageType.Center, ActionHint());
                return false;
            }

            if (phase == StovePhase.Ready && !player.InShelter())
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
            if (!Available || !view.IsOwner()) return;
            var player = ZDOMan.instance?.GetZDO(playerId);
            if (player == null || player.GetOwner() != sender ||
                player.GetPrefab() != "Player".GetStableHashCode() ||
                (player.GetPosition() - Fire.transform.position).sqrMagnitude > 4f * 4f)
                return;

            long now = ZNet.instance.GetTime().Ticks;
            var state = view.GetZDO();
            StovePhase phase = Phase(now);
            if (phase == StovePhase.NeedsAir)
            {
                state.Set(AiringUntil, now + SaunaRules.AiringSeconds * Second);
                return;
            }

            if (phase != StovePhase.Ready || now - state.GetLong(SteamStarted) < 6 * Second) return;
            state.Set(SteamStarted, now);
            state.Set(SteamUntil, now + SaunaRules.WindowSeconds(Kind) * Second);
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
                if (!stove || !stove.Available) return;
                __result += "\n" + stove.ActionHint();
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
