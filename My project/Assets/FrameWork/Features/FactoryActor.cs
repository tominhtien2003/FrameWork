using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public sealed class FactoryActor : PoolItem
    {
        [SerializeField] ActorConfig config;
        [SerializeField] ScanTarget marker;
        [SerializeField] TargetScanner scanner;
        Combatant body;
        Ability attack;
        int damage;
        float cooldown, range;
        public int Hp => body?.Hp ?? 0;
        public ActorConfig Config => config;

        public string Error()
        {
            if (!config || !marker || marker.gameObject != gameObject || !GetComponent<Collider>())
                return "Thiếu config, ScanTarget hoặc Collider trên root.";
            if (config.role != ActorRole.Player && (!scanner || scanner.gameObject != gameObject))
                return "Thiếu TargetScanner trên root.";
            return config.Error();
        }

        public void Configure(ActorConfig config, ScanTarget marker, TargetScanner scanner)
        {
            this.config = config;
            this.marker = marker;
            this.scanner = scanner;
            if (Error() is string error) throw new System.ArgumentException(error);
            ApplySettings();
        }

        void ApplySettings()
        {
            marker.SetTeam(config.role == ActorRole.Player ? 0 : 1);
            if (!scanner) return;
            scanner.TeamMask = 1;
            scanner.Radius = config.radius;
        }

        void Awake()
        {
            if (Error() is string error)
            {
                Debug.LogError(error, this);
                enabled = false;
                return;
            }
            ResetLife();
        }

        void ResetLife()
        {
            ApplySettings();
            marker.SetTargetable(true);
            marker.HealthFraction = 1f;
            if (body == null || body.MaxHp != config.health) body = new Combatant(config.health);
            else if (!body.IsAlive) body.Revive(config.health);
            else body.Heal(config.health);
            if (config.role == ActorRole.Player) attack = null;
            else if (attack == null || damage != config.damage || cooldown != config.cooldown || range != config.range)
            {
                damage = config.damage;
                cooldown = config.cooldown;
                range = config.range;
                attack = new Ability(damage, 0, cooldown, range);
            }
            else attack.ResetCooldown();
        }

        public override void OnGet() => ResetLife();

        public override void OnReturn()
        {
            marker.SetTargetable(false);
            if (scanner) scanner.Clear();
        }

        public void TakeDamage(int damage)
        {
            if (Hp == 0) return;
            body.TakeDamage(damage);
            SyncHealth();
        }

        void SyncHealth()
        {
            marker.HealthFraction = (float)Hp / body.MaxHp;
            if (body.IsAlive) return;
            marker.SetTargetable(false);
            if (OwnerPool != null) ReturnToPool();
            else gameObject.SetActive(false);
        }

        static bool IsPlayer(TargetScanHit hit) => hit.Target.TryGetComponent<FactoryActor>(out var actor)
            && actor.isActiveAndEnabled && actor.Hp > 0 && actor.config.role == ActorRole.Player;
        static readonly System.Predicate<TargetScanHit> PlayerFilter = IsPlayer;

        void Update()
        {
            if (attack == null || Hp == 0 || Time.deltaTime <= 0 ||
                !scanner.TryFindNearest<FactoryActor>(out var target, PlayerFilter)) return;
            Vector3 point = target.transform.position;
            float distance = Vector3.Distance(transform.position, point);
            if (distance > range)
            {
                if (config.role == ActorRole.Melee)
                    transform.position = Vector3.MoveTowards(transform.position, point,
                        Mathf.Min(distance, config.speed * Time.deltaTime));
                return;
            }
            if (attack.TryCast(body, target.body, distance, Time.time)) target.SyncHealth();
        }
    }
}
