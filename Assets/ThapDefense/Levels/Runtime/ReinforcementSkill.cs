using System.Collections.Generic;
using ThapDefense.Coursework;
using UnityEngine;
using UnityEngine.UI;

namespace ThapDefense.Levels {
    public class ReinforcementSkill : MonoBehaviour {
        const float Cooldown = 10f;
        const float BlockRange = .85f;
        const float SoldierHP = 65f;
        readonly List<Squad> squads = new();
        readonly Dictionary<EnemyAgent, float> nextAttack = new();
        readonly List<Button> markers = new();
        readonly List<Vector3> positions = new();
        readonly List<Vector3> directions = new();
        GameManager game;
        Button skill;
        Text label;
        Transform match;

        float readyAt;


        bool aiming;

        sealed class Squad {
            public Transform Root;
            public Vector3 Rally;
            public float Health = SoldierHP;
            public readonly List<SpriteRenderer> Soldiers = new();
        }

        public void Initialize(GameManager owner, Vector3[] extraPoints = null) {
            game = owner;
            game.EnemyBlocker = BlockAndFight;
            skill = UIFactory.Button(game.ui.hud.transform, "Reinforcements", new Vector2(1, 0),
                new Vector2(-24, 48), new Vector2(300, 72), "GỌI LÍNH", 24);
            label = skill.GetComponentInChildren<Text>();
            skill.onClick.AddListener(() => aiming = !aiming);
            for (int i = 1; i <= 5; i++) {
                int index = Mathf.RoundToInt((game.waypoints.Length - 1) * i / 6f);
                AddMarker(game.waypoints[index].position,
                    game.waypoints[index + 1].position - game.waypoints[index - 1].position);
            }
            if (extraPoints != null)
                foreach (var point in extraPoints)
                    AddMarker(point, new Vector3(.55f, -.83f));
        }

        void AddMarker(Vector3 position, Vector3 direction) {
            int slot = positions.Count;
            positions.Add(position);
            directions.Add(direction.normalized);
            var marker = UIFactory.Button(game.ui.world, "Deploy Squad " + (slot + 1),
                Vector2.one * .5f, Vector2.zero, new Vector2(124, 62), "GỌI 3 LÍNH", 19);
            marker.onClick.AddListener(() => Deploy(slot));
            marker.gameObject.SetActive(false);
            markers.Add(marker);
        }

        void LateUpdate() {
            if (!game.Initialized) return;
            if (match != game.RuntimeRoot) {
                match = game.RuntimeRoot;
                readyAt = 0;
                aiming = false;
                squads.Clear();
                nextAttack.Clear();

            }

            bool active = match && game.Flow.CanBuild;
            float remaining = Mathf.Max(0, readyAt - Time.time);
            bool available = active && remaining <= 0;
            if (!available) aiming = false;
            skill.interactable = available;
            label.text = aiming ? "HỦY GỌI LÍNH"
                : remaining > 0 ? $"GỌI LÍNH · {Mathf.CeilToInt(remaining)}s" : "GỌI 3 LÍNH";

            for (int i = 0; i < markers.Count; i++) {
                var marker = markers[i];
                marker.gameObject.SetActive(aiming && !IsOccupied(i));
                if (!marker.gameObject.activeSelf) continue;
                var screen = Camera.main.WorldToScreenPoint(positions[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(game.ui.world, screen, null, out var local);
                ((RectTransform)marker.transform).anchoredPosition = local;
            }
        }

        bool IsOccupied(int index) {
            return squads.Exists(squad => squad.Root && squad.Soldiers.Count > 0
                && (squad.Rally - positions[index]).sqrMagnitude < .0001f);
        }

        void Deploy(int index) {
            if (IsOccupied(index)) return;
            if (!aiming || !game.Flow.CanBuild || !game.RuntimeRoot || Time.time < readyAt) return;
            aiming = false;
            readyAt = Time.time + Cooldown;
            var squad = new Squad {
                Rally = positions[index],
                Root = new GameObject("Reinforcement Squad").transform
            };
            squad.Root.SetParent(game.RuntimeRoot, false);
            squad.Root.position = squad.Rally;
            squads.Add(squad);
            var direction = directions[index];
            Vector2 side = new Vector2(-direction.y, direction.x);
            squad.Health = SoldierHP;
            SoldierSheetVisual.Create(game.RuntimeRoot, squad.Rally, true);
            for (int i = -1; i <= 1; i++) {
                var body = SoldierSheetVisual.Create(squad.Root, side * (i * .26f));
                if (body) {
                    body.flipX = direction.x > 0;
                    squad.Soldiers.Add(body);
                    continue;
                }
                body = ThapDefense.DemoArt.Part(squad.Root, "Soldier", ThapDefense.DemoArt.Disc,
                    new Color(.22f, .55f, .90f), side * (i * .26f), Vector2.one * .24f, 19);
                ThapDefense.DemoArt.Part(body.transform, "Shield", ThapDefense.DemoArt.Diamond,
                    Color.white, Vector2.zero, new Vector2(.46f, .60f), 20);
                squad.Soldiers.Add(body);
            }
        }

        bool BlockAndFight(EnemyAgent enemy) {
            var squad = enemy.IsAlive ? squads.Find(candidate =>
                candidate.Root && candidate.Root.gameObject.activeInHierarchy
                && (enemy.transform.position - candidate.Rally).sqrMagnitude <= BlockRange * BlockRange) : null;
            if (squad == null) {
                nextAttack.Remove(enemy);
                return false;
            }
            var soldiers = squad.Soldiers;
            if (nextAttack.TryGetValue(enemy, out float due) && Time.time < due) return true;
            nextAttack[enemy] = Time.time + .85f;
            foreach (var soldier in soldiers) soldier.GetComponent<SoldierSheetVisual>()?.Attack(enemy.transform.position.x);
            enemy.ReceiveDamage(6 * soldiers.Count, DamageType.Physical);
            if (!enemy.IsAlive) {
                nextAttack.Remove(enemy);
                return true;
            }

            enemy.PlayAttack(soldiers[soldiers.Count - 1].transform.position.x);
            squad.Health -= enemy.Definition.type == EnemyType.Boss ? 30 : 10 + 5 * enemy.Definition.castleDamage;
            int casualty = soldiers.Count - 1;
            var animation = soldiers[casualty].GetComponent<SoldierSheetVisual>();
            if (squad.Health > 0) {
                animation?.Hit();
                return true;
            }
            if (animation) animation.Fall(game.RuntimeRoot);
            else Destroy(soldiers[casualty].gameObject);
            soldiers.RemoveAt(casualty);
            squad.Health = SoldierHP;
            if (soldiers.Count > 0) return true;

            Destroy(squad.Root.gameObject);
            squads.Remove(squad);
            nextAttack.Remove(enemy);
            return false;
        }
    }
}


