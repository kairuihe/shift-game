using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ShifterPlayer : MonoBehaviour
    {
        public static readonly string[] Names = { "Stone", "Halo", "Iris", "Flora", "Trace" };
        public static readonly float[] MaxHealth = { 200, 100, 120, 85, 80 };
        public static readonly Color[] Colors = {
            new Color(1f,.52f,.19f), new Color(1f,.86f,.4f), new Color(.36f,.89f,1f),
            new Color(.48f,.93f,.39f), new Color(.82f,.48f,1f)
        };
        [SerializeField] float walkSpeed = 5.2f, jumpHeight = 1.35f, gravity = 22f;
        [SerializeField] float[] speed = { .75f, 1f, 1.1f, .95f, 1.25f };
        [SerializeField] float[] fullTime = { 1.8f, 1.5f, 1.2f, 1.5f, 1.2f };
        [SerializeField] float[] cooldown = { 4f, 14f, 8f, 6f, 10f };
        [SerializeField] float[] baseDamage = { 55, 20, 24, 20, 18 };
        public int Form { get; private set; }
        public float[] Health = (float[])MaxHealth.Clone();
        public float[] ReadyAt = new float[5];
        readonly float[] recovery = new float[5];
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public Vector3 AimPoint { get; private set; }
        public bool OnLadder { get; set; }
        public CharacterController Body { get; private set; }
        public bool Charging => attackHeld && Time.time - attackStart >= .25f;
        public float Charge01 => attackHeld ? Mathf.Clamp01((Time.time - attackStart) / chargeDuration) : 0f;
        public float LightLeft => Mathf.Max(0, lightUntil - Time.time);
        public float ShadowLeft => Mathf.Max(0, shadowUntil - Time.time);
        public bool HasBladeOut { get; private set; }
        public Vector3 Velocity => new Vector3(planar.x, vertical, planar.z);

        readonly GameObject[] models = new GameObject[5];
        readonly ShifterPose[] poses = new ShifterPose[5];
        ShifterAim preview;
        Light sigilLight;
        Transform traceWeapon;
        readonly Transform[] effectSockets=new Transform[5];
        float nextChargeInk;
        Vector3 planar, lastSafe;
        float vertical, attackStart, chargeDuration, shiftStart, shadowUntil, lightUntil, animationUntil, damageGrace, nextComboAt, fastNovaUntil;
        float dashLeft;
        Vector3 dashDirection;
        readonly System.Collections.Generic.HashSet<ShifterEnemy> dashHits = new System.Collections.Generic.HashSet<ShifterEnemy>();
        int combo, shiftFrame = -1;
        bool attackHeld, fullCue, chargeCue, shiftHeld, shadowOpen, grounded, aimAtEnemy;
        float releasedAt = -1;
        ShifterSession Session => ShifterSession.I;
        Transform Stage => Session != null && Session.Level != null ? Session.Level.transform : transform.parent;

        void Awake()
        {
            Body = GetComponent<CharacterController>();
            Body.height = 1.7f;
            Body.radius = .34f;
            Body.center = Vector3.up * .85f;
            Body.stepOffset = .34f;
            Body.slopeLimit = 52f;
            Body.skinWidth = .035f;
            Body.minMoveDistance = 0;
            for (int i = 0; i < Names.Length; i++)
            {
                models[i] = ShifterAssets.Model(Names[i], transform);
                if (models[i] == null) continue;
                poses[i] = new ShifterPose(models[i],true);
                foreach(var bone in models[i].GetComponentsInChildren<Transform>(true))
                    if(bone.name=="EffectSocket") { effectSockets[i]=bone; break; }
                models[i].SetActive(i == 0);
            }
            if (models[4] != null)
                foreach (var t in models[4].GetComponentsInChildren<Transform>(true))
                    if (t.name == "WeaponMesh") { traceWeapon = t; break; }
            preview = new GameObject("Weapon footprint").AddComponent<ShifterAim>();
            preview.transform.SetParent(transform, false);
            sigilLight = new GameObject("Guiding light").AddComponent<Light>();
            sigilLight.transform.SetParent(transform, false);
            sigilLight.color = Colors[1]; sigilLight.range = 8; sigilLight.intensity = 3;
            sigilLight.enabled = false;
            lastSafe = transform.position;
            AimPoint = transform.position + Aim * 4;
        }

        void Update()
        {
            if (Session == null || !Session.Playing)
            {
                CancelAttack();
                shiftHeld = false;
                return;
            }
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            UpdateEffects();
            if (keys == null || mouse == null) return;
            ReadAim(mouse);
            if (Session.HasSigil && HandleShift(keys)) return;
            if (dashLeft > 0 && Form == 4) MoveDash();
            else MovePlayer(keys, mouse);
            if (Session.HasSigil && ShadowLeft <= 0 && dashLeft <= 0)
            {
                if (keys.eKey.wasPressedThisFrame && !OnLadder) UseSkill();
                if (ShadowLeft <= 0 && !OnLadder) ReadAttack(mouse);
            }
            UpdatePreview(mouse);
            UpdatePose();
        }

        void ReadAim(Mouse mouse)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Vector3 point;
            aimAtEnemy = false;
            if (ShifterCombat.FirstHit(ray.origin, ray.direction, 180, transform, out var hit))
            {
                var enemy = hit.collider.GetComponentInParent<ShifterEnemy>();
                if (enemy != null && enemy.Alive)
                {
                    point = enemy.Chest;
                    aimAtEnemy = true;
                }
                else if (hit.normal.y >= .35f) point = hit.point;
                else if (!GroundAim(ray, out point)) return;
            }
            else if (!GroundAim(ray, out point)) return;
            Vector3 dir = Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
            if (dir.sqrMagnitude < .0225f) return;
            Aim = dir.normalized;
            AimPoint = point;
        }

        bool GroundAim(Ray ray, out Vector3 point)
        {
            var plane = new Plane(Vector3.up, transform.position);
            if (plane.Raycast(ray,out var distance)) { point = ray.GetPoint(distance); return true; }
            point = AimPoint;
            return false;
        }

        bool HandleShift(Keyboard keys)
        {
            bool down = keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame;
            bool pressed = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
            if (down && shiftFrame != Time.frameCount) { shiftStart = Time.unscaledTime; shiftHeld = true; }
            if (!shiftHeld) return false;
            if (pressed && Time.unscaledTime - shiftStart >= .3f)
            {
                shiftHeld = false; CancelAttack(); Session.OpenWheel(); return true;
            }
            if (!pressed)
            {
                shiftHeld = false;
                SelectForm((Form + 1) % 5);
            }
            return false;
        }

        public void SelectForm(int next)
        {
            if (next < 0 || next >= Names.Length) return;
            shiftFrame = Time.frameCount;
            shiftHeld = false;
            CancelAttack();
            if (next == Form) return;
            if (models[Form] != null) models[Form].SetActive(false);
            dashLeft = 0; Form = next; animationUntil = 0; releasedAt = -1;
            if (models[Form] != null) models[Form].SetActive(true);
            poses[Form]?.Play("Idle", true);
            ShifterCombat.Flash(Stage,transform.position + Vector3.up*.09f, .65f, Colors[next],.27f);
            Cue("switch");
        }

        public void Warp(Vector3 feet)
        {
            bool wasEnabled = Body.enabled;
            Body.enabled = false;
            transform.position = feet;
            Body.enabled = wasEnabled;
            planar = Vector3.zero; vertical = -1; lastSafe = feet;
        }

        void MovePlayer(Keyboard keys, Mouse mouse)
        {
            if (OnLadder) { vertical = 0; planar = Vector3.zero; return; }
            var cam = Camera.main;
            Vector3 f = cam == null ? Vector3.forward : Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            Vector3 r = Vector3.Cross(Vector3.up,f);
            float x = (keys.dKey.isPressed?1:0) - (keys.aKey.isPressed?1:0);
            float z = (keys.wKey.isPressed?1:0) - (keys.sKey.isPressed?1:0);
            Vector2 input = Vector2.ClampMagnitude(new Vector2(x,z),1);
            float v = walkSpeed * speed[Form] * (ShadowLeft > 0 ? 1.5f : 1f) * (Charging && Form == 0 ? .5f : 1f);
            // An orthographic view foreshortens motion along the ground's depth axis.
            // Accelerate in the image plane so starts, stops and diagonals feel the same.
            float depthScale = cam ? Mathf.Clamp(Vector3.Dot(cam.transform.up,f),.15f,1f) : 1f;
            float scale = Mathf.Sqrt(depthScale);
            var projected = new Vector2(Vector3.Dot(planar,r), Vector3.Dot(planar,f)*depthScale);
            projected = Vector2.MoveTowards(projected,input*(v*scale),(input.sqrMagnitude>0?35:48)*scale*Time.deltaTime);
            planar = r*projected.x + f*(projected.y/depthScale);
            bool onGround = Body.isGrounded;
            if (onGround && vertical < 0) vertical = -2;
            if (onGround && keys.spaceKey.wasPressedThisFrame)
            {
                vertical = Mathf.Sqrt(2*gravity*jumpHeight);
                Cue("jump");
            }
            vertical = Mathf.Max(-28,vertical-gravity*Time.deltaTime);
            var collision = Body.Move((planar + Vector3.up*vertical)*Time.deltaTime);
            if ((collision & CollisionFlags.Above) != 0 && vertical>0) vertical=0;
            bool nowGrounded = (collision & CollisionFlags.Below) != 0;
            if (!grounded && nowGrounded && vertical < -5) { Cue("land"); Animate("Land", .13f); }
            grounded = nowGrounded;
            Vector3 facing = mouse.rightButton.isPressed || attackHeld || Time.time < animationUntil ? Aim : planar;
            if (facing.sqrMagnitude>.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),720*Time.deltaTime);
        }

        public void CancelAttack()
        {
            attackHeld = false; chargeCue = false; fullCue = false;
            if (preview != null) preview.Hide();
        }

        void ReadAttack(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame && Time.time >= recovery[Form] && !(Form == 4 && HasBladeOut))
            {
                attackHeld = true; chargeCue = false; fullCue = false; attackStart = Time.time;
                chargeDuration = fullTime[Form];
            }
            if (Charging && !chargeCue)
            {
                if (Form == 1 && fastNovaUntil > Time.time) { chargeDuration -= .3f; fastNovaUntil = 0; }
                chargeCue = true; Cue("charge");
            }
            bool full=Charging && Charge01>=1 && !fullCue;
            if (Charging && (full || Time.time>=nextChargeInk))
            {
                var socket=WeaponEffectPoint;
                ShifterInk.InScene()?.Charge(Form,socket,Charge01,full);
                if(full) { fullCue=true; Cue("full"); }
                nextChargeInk=Time.time+.085f;
            }
            if (attackHeld && mouse.leftButton.wasReleasedThisFrame)
            {
                float duration = Time.time-attackStart;
                bool charged = duration >= .25f;
                float power = Mathf.Clamp01(duration/chargeDuration);
                CancelAttack(); ReleaseAttack(charged,power);
            }
        }

        Vector3 Launch => transform.position + Vector3.up*1.04f;
        Vector3 WeaponEffectPoint => effectSockets[Form]?effectSockets[Form].position:Launch+Aim*.43f;
        Vector3 ShotDirection()
        {
            Vector3 target = AimPoint + (aimAtEnemy ? Vector3.zero : Vector3.up*.85f);
            Vector3 dir = target - Launch;
            return dir.sqrMagnitude<.01f ? Aim : dir.normalized;
        }
        Vector3 SeedEnd()
        {
            Vector3 point = aimAtEnemy ? AimPoint - Vector3.up*.85f : AimPoint;
            Vector3 delta = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(point-transform.position, Vector3.up),ShifterCombat.SeedRange);
            Vector3 probe = transform.position + delta;
            if (ShifterCombat.Ground(probe + Vector3.up*4.5f, 9f, out Vector3 ground)) return ground + Vector3.up*.09f;
            return probe + Vector3.up*.09f;
        }

        void ReleaseAttack(bool charged,float power)
        {
            Vector3 dir = Aim;
            transform.rotation = Quaternion.LookRotation(dir);
            Animate(charged ? "Release" : "Attack", charged ? .55f : .36f, true);
            if (charged) releasedAt = Time.time;
            if(Form==1 || Form==3 || Form==4) ShifterInk.InScene()?.Release(Form,WeaponEffectPoint,dir,charged);
            switch (Form)
            {
                case 0:
                    recovery[0] = Time.time + (charged? .88f:.9f);
                    StartCoroutine(Strike(0,dir,charged,power));
                    break;
                case 1:
                    if (!charged && Time.time > nextComboAt) combo = 0;
                    int step = combo;
                    recovery[1] = Time.time + (charged ? .5f : step == 2 ? .55f : .35f);
                    Vector3 heading = ShotDirection();
                    if (charged)
                        ShifterCombat.Projectile(Stage,this,ShifterShot.Nova,Launch,heading,ShifterCombat.BoltRange,11,Mathf.Lerp(35,65,power),power);
                    else if (step == 1)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up,heading).normalized*ShifterCombat.TwinOffset;
                        ShifterCombat.Projectile(Stage,this,ShifterShot.Bolt,Launch+side,heading,ShifterCombat.BoltRange,14,12,0);
                        ShifterCombat.Projectile(Stage,this,ShifterShot.Bolt,Launch-side,heading,ShifterCombat.BoltRange,14,12,0);
                    }
                    else ShifterCombat.Projectile(Stage,this,ShifterShot.Bolt,Launch,heading,ShifterCombat.BoltRange,14,step==0?baseDamage[1]:32,step==2?1:0);
                    combo = charged ? 0 : (step+1)%3;
                    nextComboAt = Time.time+1f; Cue("shot"); break;
                case 2:
                    recovery[2] = Time.time + (charged?.57f:.4f);
                    StartCoroutine(Strike(2,dir,charged,power)); break;
                case 3:
                    recovery[3] = Time.time + (charged?.55f:.9f);
                    ShifterCombat.Seed(Stage,this,Launch,SeedEnd(),charged?Mathf.Lerp(25,35,power):baseDamage[3],charged?power:-1);
                    Cue("shot"); break;
                case 4:
                    recovery[4] = Time.time+.15f;
                    HasBladeOut = true;
                    if (traceWeapon != null) traceWeapon.gameObject.SetActive(false);
                    ShifterCombat.Projectile(Stage,this,ShifterShot.Blade,Launch,ShotDirection(),ShifterCombat.BladeRange,charged?15:11,
                        charged ? (power>=1?30:Mathf.Lerp(20,25,power)) : baseDamage[4], charged?power:0);
                    Cue("shot"); break;
            }
        }

        IEnumerator Strike(int form,Vector3 direction,bool charged,float p)
        {
            Cue("swing");
            yield return new WaitForSeconds(form == 0 ? (charged?.18f:.4f) : .12f);
            if (Session == null || !Session.Playing && Time.timeScale > 0) yield break;
            Vector3 feet = transform.position;
            if (form == 0 && charged)
            {
                ShifterCombat.Wave(Stage,this,feet,ShifterCombat.WaveRadius(p), Mathf.Lerp(60,100,p),p>=1);
                yield break;
            }
            float range = ShifterCombat.MeleeRange(form,charged);
            float angle = ShifterCombat.MeleeAngle(form,charged);
            ShifterInk.InScene()?.Slash(form==0,feet,direction,range,charged);
            foreach (var foe in ShifterEnemy.Active)
            {
                if (!ShifterCombat.InCone(feet, direction,foe,range,angle)) continue;
                float damage = form == 0 ? baseDamage[0] : charged ? Mathf.Lerp(30,45,p) : baseDamage[2];
                foe.Hit(damage,form==0 ? direction*2.4f : Vector3.zero,
                    form==2 && charged && p>=1 ? .5f:0, form==2 && charged && p<1 ? 1.5f:0,
                    attackingForm:form,incoming:direction,heavy:charged);
            }
        }

        public bool UseSkill()
        {
            if (Session == null || !Session.Playing || !Session.HasSigil || ShadowLeft>0 || Time.time < ReadyAt[Form]) return false;
            bool used = Session.Level != null && Session.Level.UseSkill(Form,transform.position,Aim);
            if ((Form == 0 || Form == 3) && !used) return false;
            CancelAttack();
            ReadyAt[Form] = Time.time + cooldown[Form];
            switch(Form)
            {
                case 1:
                    lightUntil=Time.time+10;
                    foreach(var foe in ShifterEnemy.Active)
                    {
                        if(!foe.Alive || foe.Ward!=EnemyWard.Umbral || foe.WardLeft<=0)continue;
                        Vector3 delta=foe.Chest-Launch;
                        if(delta.magnitude<=4.8f && ShifterCombat.StaticReach(Launch,delta.normalized,delta.magnitude)>=delta.magnitude-.1f)
                            foe.Hit(22,Vector3.zero,attackingForm:1,incoming:delta,skill:true);
                    }
                    break;
                case 2:
                    float length = ShifterCombat.StaticReach(Launch,Aim,5);
                    ShifterInk.InScene()?.FrostJet(Launch,Launch+Aim*length);
                    foreach (var foe in ShifterEnemy.Active)
                    {
                        Vector3 delta = foe.Chest-Launch;
                        float ahead = Vector3.Dot(delta,Aim);
                        if (!foe.Alive || ahead < 0 || ahead > length+.15f || (delta-Aim*ahead).magnitude>Mathf.Lerp(.55f,1.05f,ahead/5f)) continue;
                        foe.Hit(25,Vector3.zero,1.5f,attackingForm:2,incoming:Aim,skill:true);
                    }
                    break;
                case 4:
                    lastSafe = transform.position;
                    shadowUntil=Time.time+3;
                    shadowOpen = true; Session.Level?.SetShadowPass(true,Body);
                    break;
            }
            ShifterInk.InScene()?.Cast(Form,transform.position,Aim);
            Animate("Cast",.4f,true); Cue("cast"); return true;
        }

        void UpdateEffects()
        {
            sigilLight.enabled = LightLeft > 0;
            if (sigilLight.enabled)
                sigilLight.transform.localPosition = new Vector3(Mathf.Cos(Time.time*2)*.65f,1.65f,Mathf.Sin(Time.time*2)*.65f);
            if (shadowOpen && Session.Level != null)
            {
                bool inside = Session.Level.InShadowBarrier(transform.position);
                if (!inside) lastSafe = transform.position;
                if (ShadowLeft <= 0)
                {
                    if (inside)
                    {
                        float vy = vertical; Vector3 horizontal = planar;
                        Warp(lastSafe); vertical = vy; planar=horizontal;
                    }
                    Session.Level.SetShadowPass(false,Body); shadowOpen=false;
                }
            }
        }

        public void TakeDamage(float amount,Vector3 incoming=default,Vector3? contact=null)
        {
            if (Session == null || !Session.Playing || amount<=0 || Time.time<damageGrace) return;
            Health[Form] = Mathf.Max(0,Health[Form]-amount);
            damageGrace = Time.time+.28f;
            Cue("hurt"); Animate("Hurt",.2f,true);
            ShifterInk.InScene()?.Received(contact ?? (Launch-incoming*.28f),incoming);
            if (Health[Form] <= 0) { CancelAttack(); Animate("Down",2f,true); Session.Die(); }
        }

        internal void CaughtBlade()
        {
            HasBladeOut = false;
            if (traceWeapon!=null) traceWeapon.gameObject.SetActive(true);
            recovery[4] = Mathf.Max(recovery[4],Time.time+.15f);
            Cue("catch");
        }
        internal void NovaBonus() { fastNovaUntil = Time.time+3; }
        internal void ChaseBlade(Vector3 target)
        {
            if (Form!=4) return;
            Vector3 delta = Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
            dashDirection = delta.normalized; dashLeft=Mathf.Min(delta.magnitude,6);
            dashHits.Clear();
            recovery[4] = Time.time + dashLeft/19f+.4f;
        }
        void MoveDash()
        {
            float d = Mathf.Min(dashLeft,19*Time.deltaTime);
            var flags = Body.Move(dashDirection*d + Vector3.down*.03f);
            dashLeft = (flags & CollisionFlags.Sides)!=0 ? 0 : Mathf.Max(0,dashLeft-d);
            foreach (var e in ShifterEnemy.Active)
                if (e.Alive && (e.Chest-Launch).sqrMagnitude<1.8f && dashHits.Add(e)) e.Hit(25,Vector3.zero,attackingForm:4,incoming:dashDirection,heavy:true);
        }
        void UpdatePose()
        {
            var pose = poses[Form];
            if (pose == null) return;
            Vector3 actual = transform.InverseTransformDirection(Body.velocity);
            Vector2 movement = new Vector2(actual.x,actual.z);
            bool stepping = !OnLadder && Body.isGrounded && movement.sqrMagnitude > .05f;
            float screenSpeed = movement.magnitude;
            var cam = Camera.main;
            if (stepping && cam != null)
            {
                // MovePlayer equalizes the screen-space speed of the WASD directions.
                // Use the same metric for cadence, but keep collision-resolved world
                // travel for foot contact and animation direction.
                Vector3 ground = new Vector3(Body.velocity.x,0,Body.velocity.z);
                float depth = Mathf.Clamp(-cam.transform.forward.y,.15f,1);
                screenSpeed = new Vector2(Vector3.Dot(ground,cam.transform.right),
                    Vector3.Dot(ground,cam.transform.up)).magnitude / Mathf.Sqrt(depth);
            }
            if (Time.time < animationUntil)
            {
                if (releasedAt >= 0)
                    pose.WeaponPose("Release", (Time.time-releasedAt) * 24f/14f, movement, stepping,screenSpeed);
                return;
            }
            if (OnLadder) { pose.Play("Climb"); return; }
            if (!Body.isGrounded) { pose.Play(vertical>0?"Jump":"Fall"); return; }
            if (Charging)
            {
                float held = Time.time-attackStart;
                if (held < chargeDuration)
                    pose.WeaponPose("Charge", (held-.25f)/Mathf.Max(.1f,chargeDuration-.25f), movement, stepping,screenSpeed);
                else
                    pose.WeaponPose("ChargeHold", Mathf.Repeat((held-chargeDuration)*24f/30f,1f), movement, stepping,screenSpeed);
            }
            else if (stepping) pose.Travel(movement,screenSpeed);
            else pose.Play("Idle");
        }
        void LateUpdate() => poses[Form]?.PlantFeet();

        void Animate(string clip,float duration,bool restart=false)
        {
            releasedAt = -1;
            animationUntil = Time.time+duration; poses[Form]?.Play(clip,restart);
        }
        internal void Cue(string key) { if (Session != null) Session.Cue(key,transform.position); }

        void UpdatePreview(Mouse mouse)
        {
            bool show = Session.HasSigil && (mouse.rightButton.isPressed || Charging) && ShadowLeft<=0 && !OnLadder;
            if (!show) { preview.Hide(); return; }
            preview.Draw(this,Launch,ShotDirection(),Form==3 ? SeedEnd() : AimPoint,
                Form==1 && combo==1 && Time.time<=nextComboAt);
        }
    }
}
