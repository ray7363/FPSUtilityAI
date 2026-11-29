using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieFPS
{
    public class MyDirector : MonoBehaviour, IAIDirector
    {
        [Header("Parameters")]
        [SerializeField] private List<UtilityAction> _actions;
        [SerializeField] private float paramSpeed = 0.01f;

        [Header("Context stats")]
        [SerializeField, Range(0, 1)] private float playerHealth;
        [SerializeField, Range(0, 1)] private float playerAmmo;
        [SerializeField, Range(0, 1)] private float playerProgression;
        [SerializeField, Range(0, 1)] private float playerGrenades;
        [SerializeField, Range(0, 1)] private float enemyCount;
        [SerializeField, Range(0, 1)] private float enemyPressure;
        [SerializeField, Range(0, 1)] private float timeSinceCombat;
        [SerializeField, Range(0, 1)] private float damageTakenRecent;
        [SerializeField, Range(0, 1)] private float tankSpawnTimer;

        private const int EnemyCap = 30;

        [Header("Action settings")]
        [SerializeField] private float actionCooldown = 3f;
        [SerializeField] private int hordeSize = 5;

        private float lastActionTime = -999f;

        public Dictionary<string, float> Context = new();

        public void OnGameStart(DirectorContext context, DirectorActions actions)
        {
            Context.Add("PlayerHealth", 0);
            Context.Add("PlayerAmmo", 0);
            Context.Add("PlayerProgression", 0);
            Context.Add("PlayerGrenades", 0);
            Context.Add("EnemyCount", 0);
            Context.Add("EnemyPressure", 0);
            Context.Add("TimeSinceCombat", 0);
            Context.Add("DamageTakenRecent", 0);
            Context.Add("TankSpawnTimer", 0);
        }

        public void Tick(DirectorContext context, DirectorActions actions, float deltaTime)
        {
            Context["PlayerProgression"] = context.Player.Progress;
            Context["PlayerAmmo"] = context.Player.AmmoRatio;
            Context["PlayerHealth"] = context.Player.HealthRatio;
            Context["PlayerGrenades"] = Mathf.Clamp01(context.Player.Grenades / 3f);
            Context["EnemyCount"] = Mathf.Clamp01((float)context.CountEnemies() / EnemyCap);
            Context["EnemyPressure"] = Mathf.Clamp01((float)context.CountEnemiesWithin(10f) / EnemyCap);
            Context["TimeSinceCombat"] = Mathf.Clamp01(context.Stats.TimeSinceLastCombat / 30f);
            Context["DamageTakenRecent"] = Mathf.Clamp01(context.Stats.DamageTakenInLast(5f) / 30f);
            Context["TankSpawnTimer"] = Mathf.Clamp01(Context["TankSpawnTimer"] + Mathf.Min(Time.deltaTime, 0.05f) * paramSpeed);

            playerHealth = Context["PlayerHealth"];
            playerAmmo = Context["PlayerAmmo"];
            playerProgression = Context["PlayerProgression"];
            playerGrenades = Context["PlayerGrenades"];
            enemyCount = Context["EnemyCount"];
            enemyPressure = Context["EnemyPressure"];
            timeSinceCombat = Context["TimeSinceCombat"];
            damageTakenRecent = Context["DamageTakenRecent"];
            tankSpawnTimer = Context["TankSpawnTimer"];

            var bestAction = ChooseAction();
            if (bestAction == null) return;
            if (context.GameTime - lastActionTime < actionCooldown) return;
            lastActionTime = context.GameTime;
            Debug.Log(bestAction.Name);
            switch (bestAction.Name)
            {
                case "SpawnAmmo":
                    SpawnPickup(context, actions, PickupType.Ammo);
                    break;
                case "SpawnHealing":
                    SpawnPickup(context, actions, PickupType.Health);
                    break;
                case "SpawnGrenade":
                    SpawnPickup(context, actions, PickupType.Grenade);
                    break;
                case "SpawnTank":
                    if (SpawnEnemyNearPlayer(context, actions, EnemyType.Tank, true))
                        Context["TankSpawnTimer"] = 0f;
                    break;
                case "SpawnRegularEnemy":
                    SpawnEnemyNearPlayer(context, actions, EnemyType.Common, false);
                    break;
                case "IncreaseDifficulty":
                    actions.SetEnemyDamageMultiplier(Mathf.Min(context.EnemyDamageMultiplier + 0.1f, 2f));
                    actions.SetEnemySpeedMultiplier(Mathf.Min(context.EnemySpeedMultiplier + 0.05f, 1.5f));
                    break;
                case "SpawnHorde":
                    actions.TriggerHorde(hordeSize);
                    break;
            }
        }


        private UtilityAction ChooseAction() {
            // Selection
            UtilityAction bestAction = null;
            float bestScore = -1f;
            foreach (UtilityAction utilityAction in _actions) {
                float score = utilityAction.Evaluate(Context);

                if (score > bestScore) {
                    bestScore = score;
                    bestAction = utilityAction;
                }
            }

            return bestAction;
        }

        private bool SpawnEnemyNearPlayer(DirectorContext context, DirectorActions actions, EnemyType type, bool alerted)
        {
            foreach (var point in context.EnemySpawnPoints)
            {
                float minDistance = 8f;
                float maxDistance = 20f;
                if (point.IsOccupied || point.IsVisibleToPlayer) continue;
                if (point.DistanceToPlayer < minDistance || point.DistanceToPlayer > maxDistance) continue;

                return actions.SpawnEnemy(type, point, alerted);
            }
            Debug.Log("Occupied");
            return false;
        }

        private bool SpawnPickup(DirectorContext context, DirectorActions actions, PickupType type)
        {
            foreach (var point in context.PickupSpawnPoints)
            {
                if (point.IsOccupied) continue;
                if (point.DistanceToPlayer < 5f || point.DistanceToPlayer > 20f) continue;

                return actions.SpawnPickup(type, point);
            }
            Debug.Log("Occupied");
            return false;
        }

    }
}
