using System.Collections.Generic;
using ThapDefense.Coursework;
using UnityEngine;
using UnityEngine.UI;

namespace ThapDefense.Levels {
    public class ReinforcementSkill : MonoBehaviour {
        const float Cooldown = 18f;
        const float BlockRange = .85f;
        const float SoldierHP = 65f;
        readonly List<SpriteRenderer> soldiers = new();
        readonly Dictionary<EnemyAgent, float> nextAttack = new();
        readonly List<Button> markers = new();
        GameManager game;
        Button skill;
        Text label;
        Transform match;
        Transform squad;
        float readyAt;
        float health;
        Vector3 rally;
        bool aiming;

        public void Initialize(GameManager owner) {
            game = owner;
            game.EnemyBlocker = BlockAndFight;
            skill = UIFactory.Button(game.ui.hud.transform, "Reinforcements", new Vector2(1, 0),
                new Vector2(-24, 48), new Vector2(300, 72), "GỌI LÍNH", 24);
            label = skill.GetComponentInChildren<Text>();
            skill.onClick.AddListener(() => aiming = !aiming);
            for (int i = 1; i <= 5; i++) {
                int index = Mathf.RoundToInt((game.waypoints.Length - 1) * i / 6f);
                var marker = UIFactory.Button(game.ui.world, "Deploy Squad " + i,
                    Vector2.one * .5f, Vector2.zero, new Vector2(100, 62), "ĐẶT", 22);
                marker.onClick.AddListener(() => Deploy(index));
                marker.gameObject.SetActive(false);
                markers.Add(marker);
            }
        }

        void LateUpdate() {
            if (!game.Initialized) return;
            if (match != game.RuntimeRoot) {
                match = game.RuntimeRoot;
                readyAt = 0;
                aiming = false;
                soldiers.Clear();
                nextAttack.Clear();
                squad = null;
            }

            bool active = match && game.Flow.CanBuild;
            float remaining = Mathf.Max(0, readyAt - Time.time);
            bool available = active && !squad && remaining <= 0;
            if (!available) aiming = false;
            skill.interactable = available;
            label.text = aiming ? "HỦY GỌI LÍNH" : squad ? $"LÍNH CÒN {soldiers.Count}/3"
                : remaining > 0 ? $"GỌI LÍNH · {Mathf.CeilToInt(remaining)}s" : "GỌI 3 LÍNH";

            for (int i = 0; i < markers.Count; i++) {
                var marker = markers[i];
                marker.gameObject.SetActive(aiming);
                if (!aiming) continue;
                int index = Mathf.RoundToInt((game.waypoints.Length - 1) * (i + 1) / 6f);
                var screen = Camera.main.WorldToScreenPoint(game.waypoints[index].position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(game.ui.world, screen, null, out var local);
                ((RectTransform)marker.transform).anchoredPosition = local;
            }
        }

        void Deploy(int index) {
            if (!aiming || !game.Flow.CanBuild || !game.RuntimeRoot || squad || Time.time < readyAt) return;
            aiming = false;
            readyAt = Time.time + Cooldown;
            rally = game.waypoints[index].position;
            squad = new GameObject("Reinforcement Squad").transform;
            squad.SetParent(game.RuntimeRoot, false);
            squad.position = rally;
            var direction = (game.waypoints[index + 1].position - game.waypoints[index - 1].position).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            health = SoldierHP;
            SoldierSheetVisual.Create(game.RuntimeRoot, rally, true);
            for (int i = -1; i <= 1; i++) {
                var body = SoldierSheetVisual.Create(squad, side * (i * .26f));
                if (body) {
                    body.flipX = direction.x > 0;
                    soldiers.Add(body);
                    continue;
                }
                body = ThapDefense.DemoArt.Part(squad, "Soldier", ThapDefense.DemoArt.Disc,
                    new Color(.22f, .55f, .90f), side * (i * .26f), Vector2.one * .24f, 19);
                ThapDefense.DemoArt.Part(body.transform, "Shield", ThapDefense.DemoArt.Diamond,
                    Color.white, Vector2.zero, new Vector2(.46f, .60f), 20);
                soldiers.Add(body);
            }
        }

        bool BlockAndFight(EnemyAgent enemy) {
            if (!squad || !squad.gameObject.activeInHierarchy || !enemy.IsAlive
                || (enemy.transform.position - rally).sqrMagnitude > BlockRange * BlockRange) {
                nextAttack.Remove(enemy);
                return false;
            }

            if (nextAttack.TryGetValue(enemy, out float due) && Time.time < due) return true;
            nextAttack[enemy] = Time.time + .85f;
            foreach (var soldier in soldiers) soldier.GetComponent<SoldierSheetVisual>()?.Attack(enemy.transform.position.x);
            enemy.ReceiveDamage(6 * soldiers.Count, DamageType.Physical);
            if (!enemy.IsAlive) {
                nextAttack.Remove(enemy);
                return true;
            }

            enemy.PlayAttack(soldiers[soldiers.Count - 1].transform.position.x);
            health -= enemy.Definition.type == EnemyType.Boss ? 30 : 10 + 5 * enemy.Definition.castleDamage;
            int casualty = soldiers.Count - 1;
            var animation = soldiers[casualty].GetComponent<SoldierSheetVisual>();
            if (health > 0) {
                animation?.Hit();
                return true;
            }
            if (animation) animation.Fall(game.RuntimeRoot);
            else Destroy(soldiers[casualty].gameObject);
            soldiers.RemoveAt(casualty);
            health = SoldierHP;
            if (soldiers.Count > 0) return true;

            Destroy(squad.gameObject);
            squad = null;
            nextAttack.Clear();
            return false;
        }
    }
}


