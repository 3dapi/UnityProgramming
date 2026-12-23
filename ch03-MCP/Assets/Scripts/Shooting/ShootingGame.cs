using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ShootingGame : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private ShootingCity city;
    [SerializeField] private ShootingHud hud;
    [SerializeField] private Transform player;
    [SerializeField, Min(10f)] private float stageDuration = 32f;
    [SerializeField, Min(1f)] private float moveSpeed = 8f;
    [SerializeField] private float scrollSpeed = 3.2f;

    private const int MaxLevel = 5;
    private const int FinalStage = 3;
    private const float GroundY = -4.65f;
    private const string HighScoreKey = "ShootingScene.HighScore";

    private static readonly int[] GunCounts = { 1, 2, 3, 5, 11 };
    private static readonly float[] GunArc = { 0f, 5f, 16f, 36f, 112f };
    private static readonly Color EnemyBlast = new Color(1f, .34f, .08f);
    private static readonly Color AllyBlast = new Color(.25f, .85f, 1f);

    private enum Mode { Running, Paused, GameOver, Victory }
    private enum ShotType { Gun, Missile, Enemy }
    private enum PickupType { Gun, Missile }

    private sealed class Enemy
    {
        public GameObject model;
        public int kind, hp, reward, drop;
        public float radius, speed, baseY, age, fireTime, phase;
    }

    private sealed class Shot
    {
        public GameObject model;
        public ShotType type;
        public Vector2 velocity;
        public float age;
        public int damage;
    }

    private sealed class Pickup
    {
        public GameObject model;
        public PickupType type;
        public float age;
        public float baseY;
    }

    private sealed class Burst
    {
        public GameObject model;
        public float life, age, scale;
    }

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Pickup> pickups = new List<Pickup>();
    private readonly List<Burst> bursts = new List<Burst>();
    private readonly Stack<GameObject>[] shotPools =
    {
        new Stack<GameObject>(), new Stack<GameObject>(), new Stack<GameObject>()
    };

    private Transform combatRoot;
    private ShootingAudio audioFx;
    private Mode mode;
    private int score, highScore, lives, gunLevel, missileLevel, bombs, stage, wave, spawnSerial;
    private float stageTime, waveTimer, tankTimer, fireTimer, missileTimer, invulnerable, nextStageDelay;
    private bool bossSpawned, bossDefeated;
    private bool cheatInvincible;
    private bool invincibleChordHeld, fullPowerChordHeld;
    private Vector3 cameraHome;
    private float shake;
    private float HalfWidth => gameCamera.orthographicSize * gameCamera.aspect;
    private bool PlayerProtected => cheatInvincible || invulnerable > 0f;

    public void Configure(Camera camera, ShootingCity background, ShootingHud display, Transform ship)
    {
        gameCamera = camera;
        city = background;
        hud = display;
        player = ship;
    }

    private void Awake()
    {
        if (!gameCamera) gameCamera = Camera.main;
        if (!city) city = GetComponentInChildren<ShootingCity>();
        if (!hud) hud = GetComponentInChildren<ShootingHud>();
        if (!hud) hud = gameObject.AddComponent<ShootingHud>();
        if (!player)
        {
            player = ShootingModels.CreatePlayer().transform;
            player.SetParent(transform, false);
        }

        combatRoot = new GameObject("Runtime Combat").transform;
        combatRoot.SetParent(transform, false);
        cameraHome = gameCamera.transform.position;
        city?.Build();
        hud.Build();
        audioFx = gameObject.AddComponent<ShootingAudio>();
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        Restart();
    }

    private void Restart()
    {
        ClearCombat();
        mode = Mode.Running;
        score = 0;
        lives = 3;
        gunLevel = missileLevel = 1;
        cheatInvincible = false;
        invincibleChordHeld = fullPowerChordHeld = false;
        bombs = 3;
        stage = 1;
        shake = 0;
        gameCamera.transform.position = cameraHome;
        player.gameObject.SetActive(true);
        player.SetPositionAndRotation(new Vector3(-HalfWidth * .56f, 0, 0), Quaternion.identity);
        fireTimer = missileTimer = invulnerable = 0;
        hud.SetInvincible(false);
        hud.HideMessage();
        BeginStage();
    }

    private void BeginStage()
    {
        stageTime = 0;
        wave = spawnSerial = 0;
        waveTimer = .35f;
        tankTimer = 5.5f;
        bossSpawned = bossDefeated = false;
        nextStageDelay = 0;
        string[] districts = { "HARBOR DISTRICT", "CENTRAL CITY", "ALIEN STRONGHOLD" };
        hud.ShowAlert("STAGE " + stage + "   /   " + districts[stage - 1]);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        bool start = (keyboard != null && keyboard.enterKey.wasPressedThisFrame) ||
                     (pad != null && pad.startButton.wasPressedThisFrame);
        bool pause = (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)) ||
                     (pad != null && pad.startButton.wasPressedThisFrame);

        if (mode == Mode.GameOver || mode == Mode.Victory)
        {
            if (start) Restart();
            return;
        }

        if (pause)
        {
            if (mode == Mode.Paused)
            {
                mode = Mode.Running;
                hud.HideMessage();
            }
            else
            {
                mode = Mode.Paused;
                hud.ShowMessage("PAUSED", "PRESS P / ESC / START TO RESUME");
            }
        }

        if (mode != Mode.Running) return;

        Vector2 direction = Vector2.zero;
        bool fire = false, bomb = false, focus = false;
        if (keyboard != null)
        {
            HandleCheats(keyboard);
            direction.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            direction.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            fire = keyboard.zKey.isPressed || keyboard.spaceKey.isPressed;
            bomb = keyboard.xKey.wasPressedThisFrame;
            focus = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        }
        if (pad != null)
        {
            direction += pad.leftStick.ReadValue() + pad.dpad.ReadValue();
            fire |= pad.buttonSouth.isPressed || pad.rightTrigger.isPressed;
            bomb |= pad.buttonWest.wasPressedThisFrame;
            focus |= pad.leftShoulder.isPressed;
        }

        float dt = Mathf.Min(Time.deltaTime, .05f);
        UpdatePlayer(Vector2.ClampMagnitude(direction, 1f), fire, focus, dt);
        if (bomb && bombs > 0) DetonateBomb();

        city?.Tick(dt, scrollSpeed * (1f + .12f * (stage - 1)));
        UpdateWaves(dt);
        if (mode != Mode.Running) return;
        UpdateEnemies(dt);
        if (mode != Mode.Running) return;
        UpdateShots(dt);
        UpdatePickups(dt);
        UpdateBursts(dt);
        UpdateCamera(dt);
        UpdateDisplay();
    }

    private void HandleCheats(Keyboard keyboard)
    {
        bool ctrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        bool invincibleChord = ctrlHeld && keyboard.iKey.isPressed;
        bool fullPowerChord = ctrlHeld && keyboard.jKey.isPressed;

        if (invincibleChord && !invincibleChordHeld)
        {
            cheatInvincible = !cheatInvincible;
            player.gameObject.SetActive(true);
            hud.SetInvincible(cheatInvincible);
            hud.ShowAlert(cheatInvincible ? "CHEAT / INVINCIBLE ON" : "CHEAT / INVINCIBLE OFF");
        }

        if (fullPowerChord && !fullPowerChordHeld)
        {
            gunLevel = missileLevel = MaxLevel;
            hud.ShowAlert("CHEAT / MAX WEAPON POWER");
            audioFx.Upgrade();
        }

        invincibleChordHeld = invincibleChord;
        fullPowerChordHeld = fullPowerChord;
    }

    private void UpdatePlayer(Vector2 input, bool fire, bool focus, float dt)
    {
        Vector3 pos = player.position + (Vector3)input * moveSpeed * (focus ? .48f : 1f) * dt;
        pos.x = Mathf.Clamp(pos.x, -HalfWidth + .75f, HalfWidth - .75f);
        pos.y = Mathf.Clamp(pos.y, -4.35f, 4.65f);
        pos.z = 0;
        player.position = pos;
        player.rotation = Quaternion.Slerp(player.rotation, Quaternion.Euler(input.y * -28f, 0f, input.y * 7f), 12f * dt);

        if (invulnerable > 0)
        {
            invulnerable -= dt;
            player.gameObject.SetActive(cheatInvincible || invulnerable <= 0 || Mathf.Repeat(invulnerable, .18f) > .065f);
        }

        fireTimer -= dt;
        missileTimer -= dt;
        if (!fire) return;
        if (fireTimer <= 0)
        {
            FireGun();
            fireTimer = .14f;
        }
        if (missileTimer <= 0)
        {
            FireMissiles();
            missileTimer = .82f;
        }
    }

    private void FireGun()
    {
        int count = GunCounts[gunLevel - 1];
        float arc = GunArc[gunLevel - 1];
        for (int i = 0; i < count; i++)
        {
            float fraction = count == 1 ? .5f : (float)i / (count - 1);
            float degrees = Mathf.Lerp(-arc * .5f, arc * .5f, fraction);
            Vector2 origin = (Vector2)player.position + new Vector2(.73f, (fraction - .5f) * .64f);
            SpawnShot(ShotType.Gun, origin, AngleDirection(degrees) * 19.5f, 1);
        }
        audioFx.Gun();
    }

    private void FireMissiles()
    {
        for (int i = 0; i < missileLevel; i++)
        {
            float fraction = missileLevel == 1 ? .5f : (float)i / (missileLevel - 1);
            Vector2 origin = (Vector2)player.position + new Vector2(.08f, (fraction - .5f) * .82f);
            SpawnShot(ShotType.Missile, origin, AngleDirection((fraction - .5f) * 74f) * 9.4f, 3);
        }
        audioFx.Missile();
    }

    private void UpdateWaves(float dt)
    {
        if (bossDefeated)
        {
            nextStageDelay -= dt;
            if (nextStageDelay > 0) return;
            if (stage == FinalStage)
            {
                EndGame(true);
                return;
            }
            stage++;
            bombs = Mathf.Min(5, bombs + 1);
            BeginStage();
            return;
        }

        if (bossSpawned) return;

        stageTime += dt;
        if (stageTime >= stageDuration)
        {
            bossSpawned = true;
            SpawnEnemy(4, .55f, HalfWidth + 2.2f, -1);
            hud.ShowAlert("WARNING   /   ALIEN DREADNOUGHT");
            audioFx.Warning();
            return;
        }

        waveTimer -= dt;
        tankTimer -= dt;
        if (waveTimer <= 0)
        {
            float lane = Random.Range(-2.6f, 3.6f);
            int pattern = wave % 6;
            if (pattern == 0 || pattern == 3)
            {
                int count = stage > 1 ? 4 : 3;
                for (int i = 0; i < count; i++)
                    SpawnEnemy(0, Mathf.Clamp(lane + (i - 1) * .6f, -3.5f, 4f), HalfWidth + 1f + i * 1.55f);
            }
            else if (pattern == 1 || pattern == 4)
            {
                SpawnEnemy(1, lane, HalfWidth + 1f);
                SpawnEnemy(0, Mathf.Clamp(lane - 1.8f, -3.5f, 4f), HalfWidth + 2.4f);
            }
            else
            {
                SpawnEnemy(2, lane, HalfWidth + 1.2f);
                if (stage > 1) SpawnEnemy(1, Mathf.Clamp(lane + 1.7f, -3.5f, 4f), HalfWidth + 3f);
            }
            wave++;
            waveTimer = Mathf.Max(1.2f, 2.45f - .26f * stage);
        }

        if (tankTimer <= 0)
        {
            SpawnEnemy(3, GroundY, HalfWidth + 1f);
            tankTimer = Mathf.Max(3.9f, 6.7f - stage * .55f);
        }
    }

    private void SpawnEnemy(int kind, float y, float x, int forcedDrop = -2)
    {
        GameObject model = ShootingModels.CreateEnemy(kind);
        model.transform.SetParent(combatRoot, false);
        model.transform.position = new Vector3(x, y, 0);

        int serial = spawnSerial++;
        int drop = -1;
        // Early carriers ensure both weapon paths can be upgraded; later carriers remain regular.
        if (serial < 8 || serial % 4 == 0)
            drop = serial < 8 ? serial % 2 : (serial / 4) % 2;
        if (forcedDrop != -2) drop = forcedDrop;

        int[] health = { 2, 5, 10, 7, 160 + stage * 45 };
        int[] rewards = { 100, 250, 500, 350, 5000 * stage };
        float[] radii = { .48f, .58f, .77f, .65f, 1.65f };
        float[] speeds = { 5.1f, 3.55f, 2.25f, scrollSpeed * .73f, 2.1f };
        enemies.Add(new Enemy
        {
            model = model, kind = kind, hp = health[kind] + (kind == 4 ? 0 : stage - 1),
            reward = rewards[kind], radius = radii[kind], speed = speeds[kind] * (1f + .06f * (stage - 1)),
            baseY = y, fireTime = Random.Range(.8f, 1.5f), phase = Random.value * Mathf.PI * 2,
            drop = drop
        });
    }

    private void UpdateEnemies(float dt)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (mode != Mode.Running) break;
            Enemy enemy = enemies[i];
            enemy.age += dt;
            Transform tr = enemy.model.transform;
            Vector3 pos = tr.position;

            if (enemy.kind == 4)
            {
                float holdingX = HalfWidth - 3.15f;
                pos.x = Mathf.MoveTowards(pos.x, holdingX, enemy.speed * dt);
                pos.y = Mathf.Sin(enemy.age * .87f) * 2.1f + .05f;
            }
            else
            {
                pos.x -= enemy.speed * dt;
                if (enemy.kind != 3)
                {
                    float amplitude = enemy.kind == 0 ? .65f : 1.02f;
                    pos.y = Mathf.Clamp(enemy.baseY + Mathf.Sin(enemy.age * 2.1f + enemy.phase) * amplitude, -3.7f, 4.15f);
                    tr.rotation = Quaternion.Euler(0, 0, Mathf.Cos(enemy.age * 2.1f + enemy.phase) * 9f);
                }
            }
            tr.position = pos;

            if (pos.x < -HalfWidth - 2.2f)
            {
                Destroy(enemy.model);
                enemies.RemoveAt(i);
                continue;
            }

            enemy.fireTime -= dt;
            if (enemy.fireTime <= 0 && pos.x < HalfWidth - .45f && pos.x > -HalfWidth + .7f)
            {
                EnemyFire(enemy);
                float[] interval = { 2.6f, 1.75f, 1.5f, 1.85f, .53f };
                enemy.fireTime = interval[enemy.kind] / (1f + .13f * (stage - 1)) + Random.Range(-.12f, .18f);
            }

            if (!PlayerProtected && ((Vector2)(pos - player.position)).sqrMagnitude < Mathf.Pow(enemy.radius + .23f, 2))
            {
                if (enemy.kind != 4) DamageEnemy(i, enemy.hp);
                HitPlayer();
            }
        }
    }

    private void EnemyFire(Enemy enemy)
    {
        Vector2 origin = enemy.model.transform.position;
        origin.x -= enemy.kind == 4 ? 1.2f : .25f;
        Vector2 aim = ((Vector2)player.position - origin).normalized;
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        float velocity = 4.1f + .65f * stage;
        if (enemy.kind == 4)
        {
            int count = enemy.hp < (160 + stage * 45) / 2 ? 9 : 5;
            for (int i = 0; i < count; i++)
                SpawnShot(ShotType.Enemy, origin, AngleDirection(angle + (i - (count - 1) * .5f) * 14f) * velocity, 1);
            SpawnShot(ShotType.Enemy, origin + Vector2.up * .7f, AngleDirection(180 + Mathf.Sin(enemy.age * 3f) * 42f) * (velocity + 1.6f), 1);
            SpawnShot(ShotType.Enemy, origin - Vector2.up * .7f, AngleDirection(180 - Mathf.Sin(enemy.age * 3f) * 42f) * (velocity + 1.6f), 1);
        }
        else if (enemy.kind == 2)
        {
            for (int i = -1; i <= 1; i++)
                SpawnShot(ShotType.Enemy, origin, AngleDirection(angle + i * 17f) * velocity, 1);
        }
        else
        {
            SpawnShot(ShotType.Enemy, origin, aim * velocity, 1);
        }
    }

    private void SpawnShot(ShotType type, Vector2 position, Vector2 velocity, int damage)
    {
        Stack<GameObject> pool = shotPools[(int)type];
        GameObject model = pool.Count > 0 ? pool.Pop() :
            ShootingModels.CreateProjectile(type == ShotType.Enemy, type == ShotType.Missile);
        model.transform.SetParent(combatRoot, false);
        model.transform.SetPositionAndRotation(new Vector3(position.x, position.y, -.12f), RotationFor(velocity));
        model.SetActive(true);
        shots.Add(new Shot { model = model, type = type, velocity = velocity, damage = damage });
    }

    private void UpdateShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            shot.age += dt;
            if (shot.age > 6f)
            {
                RecycleShot(i);
                continue;
            }
            Transform tr = shot.model.transform;
            Vector2 before = tr.position;

            if (shot.type == ShotType.Missile)
            {
                Enemy target = FindMissileTarget(before);
                if (target != null)
                {
                    Vector2 toward = ((Vector2)target.model.transform.position - before).normalized;
                    float heading = Mathf.Atan2(shot.velocity.y, shot.velocity.x) * Mathf.Rad2Deg;
                    float desired = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg;
                    heading = Mathf.MoveTowardsAngle(heading, desired, 360f * dt);
                    shot.velocity = AngleDirection(heading) * Mathf.Min(13.5f, 9.4f + shot.age * 6f);
                }
            }

            Vector2 after = before + shot.velocity * dt;
            tr.SetPositionAndRotation(new Vector3(after.x, after.y, -.12f), RotationFor(shot.velocity));
            bool used = false;
            if (shot.type == ShotType.Enemy)
            {
                if (!PlayerProtected && SegmentDistanceSquared(before, after, player.position) < .24f * .24f)
                {
                    HitPlayer();
                    used = true;
                }
            }
            else
            {
                for (int e = enemies.Count - 1; e >= 0; e--)
                {
                    Enemy enemy = enemies[e];
                    float radius = enemy.radius + (shot.type == ShotType.Missile ? .18f : .06f);
                    if (SegmentDistanceSquared(before, after, enemy.model.transform.position) > radius * radius)
                        continue;

                    Vector3 impact = new Vector3(after.x, after.y, -.3f);
                    MakeBurst(impact, shot.type == ShotType.Missile ? EnemyBlast : AllyBlast,
                        shot.type == ShotType.Missile ? .44f : .16f, .18f);
                    DamageEnemy(e, shot.damage);
                    used = true;
                    break;
                }
            }

            if (used || Mathf.Abs(after.x) > HalfWidth + 4f || Mathf.Abs(after.y) > 8f)
                RecycleShot(i);
            if (mode != Mode.Running) break;
        }
    }

    private Enemy FindMissileTarget(Vector2 at)
    {
        Enemy nearest = null;
        float best = float.MaxValue;
        foreach (Enemy enemy in enemies)
        {
            Vector2 delta = (Vector2)enemy.model.transform.position - at;
            float cost = delta.sqrMagnitude + (delta.x < -.5f ? 22f : 0f);
            if (cost >= best) continue;
            best = cost;
            nearest = enemy;
        }
        return nearest;
    }

    private void RecycleShot(int index)
    {
        Shot shot = shots[index];
        shot.model.SetActive(false);
        shotPools[(int)shot.type].Push(shot.model);
        shots.RemoveAt(index);
    }

    private void DamageEnemy(int index, int damage)
    {
        Enemy enemy = enemies[index];
        enemy.hp -= damage;
        if (enemy.hp > 0) return;

        Vector3 pos = enemy.model.transform.position;
        MakeBurst(pos, EnemyBlast, enemy.kind == 4 ? 3f : enemy.radius * 1.65f, enemy.kind == 4 ? .8f : .42f);
        score += enemy.reward;
        RecordScore();
        audioFx.Explosion(enemy.kind == 4);
        shake = Mathf.Max(shake, enemy.kind == 4 ? .38f : .065f);

        if (enemy.drop >= 0)
            SpawnPickup((PickupType)enemy.drop, pos);
        if (enemy.kind == 4)
        {
            bossDefeated = true;
            nextStageDelay = 3.5f;
            for (int i = shots.Count - 1; i >= 0; i--)
                if (shots[i].type == ShotType.Enemy) shots[i].age = 100f;
            hud.ShowAlert("STAGE " + stage + " CLEAR   /   +" + enemy.reward.ToString("N0"));
        }
        Destroy(enemy.model);
        enemies.RemoveAt(index);
    }

    private void SpawnPickup(PickupType type, Vector3 position)
    {
        GameObject model = ShootingModels.CreatePickup(type == PickupType.Missile);
        model.transform.SetParent(combatRoot, false);
        position.z = -.4f;
        position.y = Mathf.Clamp(position.y, -4.2f, 4.2f);
        model.transform.position = position;
        pickups.Add(new Pickup { model = model, type = type, baseY = position.y });
    }

    private void UpdatePickups(float dt)
    {
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = pickups[i];
            pickup.age += dt;
            Transform tr = pickup.model.transform;
            Vector3 pos = tr.position;
            Vector2 toward = (Vector2)(player.position - pos);
            if (toward.sqrMagnitude < 1.7f * 1.7f)
                pos += (Vector3)toward.normalized * 5.5f * dt;
            else
            {
                pos.x -= 2.0f * dt;
                pos.y = pickup.baseY + Mathf.Sin(pickup.age * 3f) * .24f;
            }
            tr.position = pos;
            tr.rotation = Quaternion.Euler(0, Mathf.Sin(pickup.age * 3f) * 24f, 0);
            if (((Vector2)(player.position - pos)).sqrMagnitude < .58f * .58f)
            {
                if (pickup.type == PickupType.Gun)
                {
                    if (gunLevel < MaxLevel) gunLevel++;
                    else score += 1000;
                    hud.ShowAlert("GUN   LV " + gunLevel + (gunLevel == MaxLevel ? "   /   MAX POWER" : ""));
                }
                else
                {
                    if (missileLevel < MaxLevel) missileLevel++;
                    else score += 1000;
                    hud.ShowAlert("HOMING   LV " + missileLevel + (missileLevel == MaxLevel ? "   /   MAX POWER" : ""));
                }
                score += 150;
                RecordScore();
                MakeBurst(tr.position, AllyBlast, .65f, .3f);
                audioFx.Upgrade();
                Destroy(pickup.model);
                pickups.RemoveAt(i);
            }
            else if (pos.x < -HalfWidth - 1.5f || pickup.age > 18f)
            {
                Destroy(pickup.model);
                pickups.RemoveAt(i);
            }
        }
    }

    private void HitPlayer()
    {
        if (PlayerProtected || mode != Mode.Running) return;
        MakeBurst(player.position, AllyBlast, 1.6f, .68f);
        audioFx.Explosion(true);
        shake = .3f;
        lives--;
        if (lives <= 0)
        {
            EndGame(false);
            return;
        }
        gunLevel = Mathf.Max(1, gunLevel - 1);
        missileLevel = Mathf.Max(1, missileLevel - 1);
        invulnerable = 2.7f;
        player.position = new Vector3(-HalfWidth * .65f, 0, 0);
        // Clear bullets close to the respawn location without removing distant attack patterns.
        foreach (Shot shot in shots)
            if (shot.type == ShotType.Enemy && Vector2.Distance(shot.model.transform.position, player.position) < 3.5f)
                shot.age = 100f;
        hud.ShowAlert("SHIP LOST   /   " + lives + " REMAINING");
    }

    private void DetonateBomb()
    {
        bombs--;
        invulnerable = Mathf.Max(invulnerable, 1.4f);
        MakeBurst(player.position, AllyBlast, 8.5f, .65f);
        foreach (Shot shot in shots)
            if (shot.type == ShotType.Enemy) shot.age = 100f;
        for (int i = enemies.Count - 1; i >= 0; i--)
            DamageEnemy(i, enemies[i].kind == 4 ? 50 : 30);
        shake = .48f;
        audioFx.Explosion(true);
        hud.ShowAlert("PULSE BOMB   /   " + bombs + " REMAINING");
    }

    private void MakeBurst(Vector3 pos, Color color, float size, float life)
    {
        GameObject model = ShootingModels.CreateExplosion(color, size);
        model.transform.SetParent(combatRoot, false);
        pos.z = -.5f;
        model.transform.position = pos;
        bursts.Add(new Burst { model = model, scale = size, life = life });
    }

    private void UpdateBursts(float dt)
    {
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            Burst burst = bursts[i];
            burst.age += dt;
            float t = burst.age / burst.life;
            if (t >= 1f)
            {
                Destroy(burst.model);
                bursts.RemoveAt(i);
            }
            else
            {
                float size = burst.scale * (t < .65f ? Mathf.Lerp(.35f, 1.2f, t / .65f) : Mathf.Lerp(1.2f, .05f, (t - .65f) / .35f));
                burst.model.transform.localScale = Vector3.one * size;
                burst.model.transform.Rotate(0, 0, 90 * dt);
            }
        }
    }

    private void UpdateCamera(float dt)
    {
        shake = Mathf.MoveTowards(shake, 0, dt * 1.7f);
        Vector2 offset = Random.insideUnitCircle * shake * .3f;
        gameCamera.transform.position = cameraHome + (Vector3)offset;
    }

    private void UpdateDisplay()
    {
        float progress = bossSpawned ? 1f : Mathf.Clamp01(stageTime / stageDuration);
        if (bossSpawned && !bossDefeated)
        {
            foreach (Enemy enemy in enemies)
                if (enemy.kind == 4)
                    progress = Mathf.Clamp01((float)enemy.hp / (160 + stage * 45));
        }
        hud.UpdateHud(score, highScore, lives, gunLevel, missileLevel, bombs, stage, progress);
    }

    private void RecordScore()
    {
        if (score <= highScore) return;
        highScore = score;
        PlayerPrefs.SetInt(HighScoreKey, highScore);
    }

    private void EndGame(bool victory)
    {
        mode = victory ? Mode.Victory : Mode.GameOver;
        if (!victory) player.gameObject.SetActive(false);
        else player.gameObject.SetActive(true);
        UpdateDisplay();
        hud.ShowMessage(victory ? "MISSION COMPLETE" : "GAME OVER",
            "SCORE  " + score.ToString("D8") + "\nPRESS ENTER / START TO FLY AGAIN");
        PlayerPrefs.Save();
    }

    private void ClearCombat()
    {
        for (int i = shots.Count - 1; i >= 0; i--) RecycleShot(i);
        foreach (Enemy enemy in enemies) Destroy(enemy.model);
        foreach (Pickup pickup in pickups) Destroy(pickup.model);
        foreach (Burst burst in bursts) Destroy(burst.model);
        enemies.Clear();
        pickups.Clear();
        bursts.Clear();
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    private static Vector2 AngleDirection(float degrees)
    {
        float angle = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private static Quaternion RotationFor(Vector2 direction)
    {
        return Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    private static float SegmentDistanceSquared(Vector2 a, Vector2 b, Vector2 point)
    {
        Vector2 segment = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / Mathf.Max(.00001f, segment.sqrMagnitude));
        return (point - (a + segment * t)).sqrMagnitude;
    }
}

