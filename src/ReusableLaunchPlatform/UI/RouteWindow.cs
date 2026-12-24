using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    /// <summary>The mod's one window: proving flights, certified routes and pending deliveries.</summary>
    internal class RouteWindow : IDisposable
    {
        private const string LockId = "ReusableLaunchPlatformWindow";
        private const float Width = 340;
        private const float SmallButton = 24;
        // Beyond this many entries the list scrolls instead of growing.
        private const int ScrollAfter = 5;

        public static bool Visible;

        private readonly RouteScenario scenario;
        private readonly int windowId = "ReusableLaunchPlatform".GetHashCode();
        // Routes the player has opened or closed by hand, until the window is reopened.
        private readonly Dictionary<string, bool> toggled = new Dictionary<string, bool>();
        // The rendezvous target chosen for each route, and the route whose list of targets is open.
        private readonly Dictionary<string, string> chosen = new Dictionary<string, string>();
        private string picking;
        private List<RendezvousTarget> targets = new List<RendezvousTarget>();
        private bool wasVisible;
        private Rect rect = new Rect(300, 100, Width, 0);
        private Vector2 scroll;
        private PayloadInspector payload;
        private float nextInspect;
        private bool locked;
        private bool uiHidden;
        private Action pending;

        // Deleting a route or cancelling an order takes a second click.
        private string confirmId;
        private float confirmUntil;

        private GUIStyle label, button, field, box;

        public RouteWindow(RouteScenario scenario)
        {
            this.scenario = scenario;
            GameEvents.onHideUI.Add(HideUI);
            GameEvents.onShowUI.Add(ShowUI);
        }

        private void HideUI() => uiHidden = true;

        private void ShowUI() => uiHidden = false;

        public void Dispose()
        {
            GameEvents.onHideUI.Remove(HideUI);
            GameEvents.onShowUI.Remove(ShowUI);
            SetLock(false);
        }

        public void Update()
        {
            // Button presses are applied here so the lists do not change halfway through drawing.
            Action action = pending;
            pending = null;
            action?.Invoke();

            if (Visible && !wasVisible)
            {
                toggled.Clear();
                picking = null;
                nextInspect = 0;
            }
            wasVisible = Visible;

            if (confirmId != null && Time.unscaledTime > confirmUntil) confirmId = null;

            if (Visible && HighLogic.LoadedSceneIsEditor && Time.unscaledTime >= nextInspect)
            {
                nextInspect = Time.unscaledTime + 0.5f;
                payload = PayloadInspector.Inspect();
                targets = Rendezvous.All();
            }
            // Stop clicks on the window from also picking up parts behind it.
            SetLock(Visible && !uiHidden && HighLogic.LoadedSceneIsEditor
                && rect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)));
        }

        private void SetLock(bool wanted)
        {
            if (wanted == locked) return;
            locked = wanted;
            if (wanted) InputLockManager.SetControlLock(ControlTypes.EDITOR_LOCK, LockId);
            else InputLockManager.RemoveControlLock(LockId);
        }

        public void Draw()
        {
            if (!Visible || uiHidden) return;
            GUI.skin = HighLogic.Skin;
            CreateStyles();
            // A height of zero lets the window shrink to fit when details are collapsed.
            if (Event.current.type == EventType.Layout) rect.height = 0;
            rect = GUILayout.Window(windowId, rect, Contents, "Reusable Launch Platform", GUILayout.Width(Width));
        }

        private void CreateStyles()
        {
            if (label != null) return;
            var tight = new RectOffset(2, 2, 1, 1);
            label = new GUIStyle(HighLogic.Skin.label) { fontSize = 12, margin = tight, padding = tight };
            button = new GUIStyle(HighLogic.Skin.button)
            {
                fontSize = 12,
                margin = tight,
                padding = new RectOffset(6, 6, 3, 3),
            };
            field = new GUIStyle(HighLogic.Skin.textField) { fontSize = 12, margin = tight };
            box = new GUIStyle(HighLogic.Skin.box) { margin = tight, padding = new RectOffset(4, 4, 3, 3) };
        }

        private void Contents(int id)
        {
            bool scrolls = scenario.Routes.Count + scenario.Orders.Count > ScrollAfter;
            if (scrolls) scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(420));

            if (HighLogic.LoadedSceneIsEditor && payload != null) DrawCraft();

            if (scenario.Routes.Count == 0)
                GUILayout.Label("No routes yet. Put a Mock Payload in orbit and separate it from the engines.", label);

            foreach (RouteRecord route in Sorted())
            {
                GUILayout.BeginVertical(box);
                if (route.status == RouteStatus.Proving) DrawProving(route);
                else DrawCertified(route);
                GUILayout.EndVertical();
            }

            foreach (DeliveryOrder order in scenario.Orders) DrawOrder(order);

            if (Settings.DebugTools && HighLogic.LoadedSceneIsEditor
                && GUILayout.Button("Debug: fly this craft in orbit (free)", button))
                pending = () => OrderDesk.DebugSpawn(scenario);

            if (scrolls) GUILayout.EndScrollView();
            GUI.DragWindow();
        }

        /// <summary>Whether the craft in the VAB is within the route's mass and size limits.</summary>
        private bool Fits(RouteRecord route) =>
            HighLogic.LoadedSceneIsEditor && payload != null
            && route.Envelope.FitsMass(payload.Mass)
            && route.Envelope.FitsSize(payload.Size.x, payload.Size.y, payload.Size.z);

        // Proving flights, then routes that can take this craft, then the rest; cheapest launch first.
        private List<RouteRecord> Sorted() => scenario.Routes
            .OrderBy(route => route.status == RouteStatus.Proving ? 0 : Fits(route) ? 1 : 2)
            .ThenBy(route => route.prepaid > 0 ? 0 : route.LaunchPrice)
            .ToList();

        private void DrawCraft()
        {
            string crew = payload.Crew.Count == 0 ? ""
                : " | crew: " + string.Join(", ", payload.Crew.Select(seat => seat.Name));
            GUILayout.Label($"This craft: {payload.Mass:F2} t | " +
                $"{payload.Size.x:F1} x {payload.Size.y:F1} x {payload.Size.z:F1} m{crew}", label);
        }

        private void DrawProving(RouteRecord route)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Proving: " + route.name, label);
            DrawDelete(route);
            GUILayout.EndHorizontal();
            GUILayout.Label(route.hint, label);
        }

        private void DrawCertified(RouteRecord route)
        {
            if (!toggled.TryGetValue(route.id, out bool open)) open = Fits(route);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(open ? "v" : ">", button, GUILayout.Width(SmallButton)))
                pending = () => toggled[route.id] = !open;
            route.name = GUILayout.TextField(route.name, field);
            DrawDelete(route);
            GUILayout.EndHorizontal();

            GUILayout.Label($"{route.periapsis / 1000:F0} x {route.apoapsis / 1000:F0} km | " +
                $"{route.payloadMass:F1} t | {route.diameter:F2} m wide x {route.height:F2} m tall", label);

            if (open)
            {
                GUILayout.Label($"{route.body}, inclination {route.inclination:F1} deg, " +
                    $"takes {KSPUtil.PrintTimeCompact(route.duration, false)}", label);
                GUILayout.Label($"Launch {route.LaunchPrice:N0} (cost {route.launchCost:N0}, " +
                    $"recovered {route.recovered:N0}{Premium()})", label);
                if (route.prepaid > 0)
                    GUILayout.Label("Next launch is prepaid: you pay for the craft only.", label);
                if (HighLogic.LoadedSceneIsEditor && payload != null) DrawOrderButtons(route);
            }
        }

        private static string Premium()
        {
            float percent = LaunchDifficulty.Current.premium;
            return percent > 0 ? $", +{percent:0.#}% premium" : "";
        }

        private void DrawOrderButtons(RouteRecord route)
        {
            List<string> problems = OrderDesk.Problems(route, payload);
            foreach (string problem in problems) GUILayout.Label(problem, label);

            LaunchDifficulty difficulty = LaunchDifficulty.Current;
            double failure = difficulty.FailureOdds(route.successes);
            double catastrophe = difficulty.CatastropheOdds(route.successes);
            if (failure + catastrophe > 0)
                GUILayout.Label($"Risk: {failure * 100:0.#}% failure, {catastrophe * 100:0.#}% catastrophe " +
                    $"(delivered {route.successes})", label);

            RendezvousTarget target = DrawTargetPicker(route);

            double price = OrderDesk.Price(route, payload);
            GUI.enabled = problems.Count == 0;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Order: {price:N0}", button))
                pending = () => OrderDesk.Place(scenario, route, false, target);
            if (GUILayout.Button($"Order & fly: {price:N0}", button))
                pending = () => OrderDesk.Place(scenario, route, true, target);
            GUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        /// <summary>A button showing the rendezvous target, which opens into the list of choices.</summary>
        private RendezvousTarget DrawTargetPicker(RouteRecord route)
        {
            List<RendezvousTarget> reachable = targets.Where(t => Rendezvous.InReach(t, route.body,
                route.semiMajorAxis, route.eccentricity, route.inclination)).ToList();
            chosen.TryGetValue(route.id, out string id);
            RendezvousTarget target = reachable.Find(t => t.Id == id);

            if (reachable.Count == 0)
            {
                GUILayout.Label("Rendezvous: no vessel is near this route's orbit.", label);
                return null;
            }

            if (GUILayout.Button("Rendezvous: " + (target?.Name ?? "none"), button))
                pending = () => picking = picking == route.id ? null : route.id;

            if (picking != route.id) return target;

            if (GUILayout.Button("None", button)) Choose(route, null);
            foreach (RendezvousTarget option in reachable)
                if (GUILayout.Button($"{option.Name} ({option.Orbit.PeA / 1000:F0} x " +
                    $"{option.Orbit.ApA / 1000:F0} km)", button))
                    Choose(route, option.Id);
            return target;
        }

        private void Choose(RouteRecord route, string targetId) => pending = () =>
        {
            chosen[route.id] = targetId;
            picking = null;
        };

        private void DrawDelete(RouteRecord route) =>
            DrawConfirmed(route.id, () => scenario.Routes.Remove(route));

        /// <summary>A small X that asks "Sure?" before doing something that cannot be undone.</summary>
        private void DrawConfirmed(string id, Action confirmed)
        {
            bool confirming = confirmId == id;
            if (!GUILayout.Button(confirming ? "Sure?" : "X", button,
                GUILayout.Width(confirming ? SmallButton * 2 : SmallButton))) return;

            if (confirming) pending = confirmed;
            else
                pending = () =>
                {
                    confirmId = id;
                    confirmUntil = Time.unscaledTime + 3f;
                };
        }

        private void DrawOrder(DeliveryOrder order)
        {
            double left = Math.Max(0, order.dueUT - Planetarium.GetUniversalTime());
            GUILayout.BeginHorizontal(box);
            string to = order.targetId == "" ? "" : " to " + order.targetName;
            GUILayout.Label($"{order.vesselName}{to}: arrives in {KSPUtil.PrintTimeCompact(left, false)}", label);
            if (HighLogic.LoadedScene == GameScenes.SPACECENTER
                && GUILayout.Button("Warp & fly", button, GUILayout.ExpandWidth(false)))
                pending = () => FlyNow.FromSpaceCenter(order);
            DrawConfirmed(order.id, () => DeliveryProcessor.Cancel(scenario, order));
            GUILayout.EndHorizontal();
        }
    }
}
