using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftGame
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ShiftPlayer : MonoBehaviour
    {
        public HeroId CurrentHero { get { return (HeroId)CurrentIndex; } }
        public int CurrentIndex { get; private set; }
        public float Health { get { return game.Progress[CurrentIndex].Health; } }
        public float MaxHealth { get { return Definition.BaseHealth+game.Progress[CurrentIndex].HealthLevel*20; } }
        public HeroDefinition Definition { get { return ShiftGameController.Heroes[CurrentIndex]; } }
        public float MoveSpeed { get { return Definition.BaseSpeed*(1+.08f*game.Progress[CurrentIndex].SpeedLevel); } }
        public float WeaponDamage { get { return Definition.Damage*(1+.22f*game.Progress[CurrentIndex].WeaponLevel); } }
        public float[] Cooldowns = new float[5];
        public Vector3 Velocity { get; private set; }
        public CharacterController Controller { get; private set; }
        public MonoBehaviour FrozenTarget;
        public bool IsAiming { get; private set; }
        public bool IsGrounded { get { return Controller && Controller.isGrounded; } }
        public float Charge01 { get { return charging?Mathf.Clamp01((Time.time-chargeStart)/1.15f):0; } }
        public string InteractionHint { get; private set; } = "";
        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        public Vector3 LastGroundPosition { get { return lastGroundPosition; } }
        public bool IsInvulnerable { get { return Time.time<invulnerableUntil; } }
        public bool IsCharging { get { return charging; } }
        public bool ChargeReady { get { return charging && Charge01>=.999f; } }
        public bool LastAttackWasHeavy { get; private set; }
        public float AttackAnimationRemaining { get { return attackAnim; } }
        public bool ChargeEffectsVisible { get { return chargeEffects && chargeEffects.Visible; } }
        ShiftGameController game;
        Transform visualRoot;
        GameObject[] models=new GameObject[5];
        Transform[] rightArms=new Transform[5], leftArms=new Transform[5], rightLegs=new Transform[5], leftLegs=new Transform[5], weapons=new Transform[5];
        Vector3[] rightArmPosition=new Vector3[5],leftArmPosition=new Vector3[5];
        ShiftChargeEffects chargeEffects;
        Quaternion[] rightArmBase=new Quaternion[5],leftArmBase=new Quaternion[5],rightLegBase=new Quaternion[5],leftLegBase=new Quaternion[5];
        float[] attackReady=new float[5];
        float vertical, chargeStart, attackAnim, invulnerableUntil, groundGrace, jumpBuffer;
        bool charging,chargeReadySound,chargeStartSound;
        float attackDuration=.28f;
        float moveAmount;
        LineRenderer aimLine,aimRing;
        Transform groundRing;
        Material ringMat;
        Vector3 facing=Vector3.forward;
        MonoBehaviour nearbyAbility, nearbyInteraction;
        float nextScan;
        Vector3 lastGroundPosition;
        Transform standingOn;
        Vector3 standingLocal,standingWorld;

        public void Initialize(ShiftGameController owner)
        {
            game=owner;
            Controller=GetComponent<CharacterController>();
            Controller.height=1.8f; Controller.radius=.34f; Controller.center=new Vector3(0,.9f,0);
            Controller.stepOffset=.36f; Controller.slopeLimit=60; Controller.skinWidth=.04f;
            visualRoot=new GameObject("Hero visual — motion independent").transform;
            visualRoot.SetParent(transform,false);
            for(int i=0;i<5;i++)
            {
                var prefab=Resources.Load<GameObject>("ShiftArt/"+ShiftGameController.Heroes[i].Name);
                models[i]=prefab?Instantiate(prefab,visualRoot):CreateFallback(i,visualRoot);
                models[i].name=ShiftGameController.Heroes[i].Name;
                models[i].transform.localPosition=Vector3.zero;
                models[i].transform.localRotation=Quaternion.identity;
                foreach(var col in models[i].GetComponentsInChildren<Collider>()) Destroy(col);
                ShiftVisual.FixMaterials(models[i]);
                rightArms[i]=FindPart(models[i].transform,"ArmR"); leftArms[i]=FindPart(models[i].transform,"ArmL");
                weapons[i]=FindPart(models[i].transform,"Weapon");
                rightArmPosition[i]=rightArms[i]?rightArms[i].localPosition:Vector3.zero;
                leftArmPosition[i]=leftArms[i]?leftArms[i].localPosition:Vector3.zero;
                rightLegs[i]=FindPart(models[i].transform,"LegR"); leftLegs[i]=FindPart(models[i].transform,"LegL");
                rightArmBase[i]=rightArms[i]?rightArms[i].localRotation:Quaternion.identity;
                leftArmBase[i]=leftArms[i]?leftArms[i].localRotation:Quaternion.identity;
                rightLegBase[i]=rightLegs[i]?rightLegs[i].localRotation:Quaternion.identity;
                leftLegBase[i]=leftLegs[i]?leftLegs[i].localRotation:Quaternion.identity;
                models[i].SetActive(i==0);
            }
            aimLine=ShiftVisual.Line("Aim trajectory",transform,Definition.Color,.055f);
            aimRing=ShiftVisual.Line("Aim landing",transform,Definition.Color,.035f);
            aimLine.enabled=false; aimRing.enabled=false;
            var ring=new GameObject("Hero ring"); groundRing=ring.transform; groundRing.SetParent(transform,false);
            var lr=ring.AddComponent<LineRenderer>(); lr.useWorldSpace=false; lr.loop=true; lr.positionCount=48;
            lr.startWidth=lr.endWidth=.065f; ringMat=ShiftVisual.Material(Definition.Color,true); lr.sharedMaterial=ringMat;
            for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;lr.SetPosition(i,new Vector3(Mathf.Cos(a)*.53f,.04f,Mathf.Sin(a)*.53f));}
            var energy=new GameObject("Weapon charge effects");energy.transform.SetParent(transform,false);
            chargeEffects=energy.AddComponent<ShiftChargeEffects>();chargeEffects.Initialize();
            lastGroundPosition=transform.position;
        }
        void Update()
        {
            if(!game || game.Paused || game.Won)
            { CancelCharge();IsAiming=false;if(aimLine){aimLine.enabled=false;aimRing.enabled=false;}return; }
            // Health changes only through explicit damage, paid upgrades or checkpoint restoration.
            for(int i=0;i<5;i++)Cooldowns[i]=Mathf.Max(0,Cooldowns[i]-Time.deltaTime);
            HandleMovement();
            HandleCombat();
            if(Time.time>nextScan){ScanInteractions();nextScan=Time.time+.12f;}
            var kb=Keyboard.current;
            if(kb!=null && kb.eKey.wasPressedThisFrame)UseAbility();
            if(kb!=null && kb.fKey.wasPressedThisFrame && nearbyInteraction is IShiftInteractable interaction)interaction.Interact(this);
            Animate();
            UpdateChargeEffects();
            if(transform.position.y < -12f) game.Respawn();
        }
        void HandleMovement()
        {
            var kb=Keyboard.current;
            Vector2 input=Vector2.zero;
            if(kb!=null)
            {
                input.x=(kb.dKey.isPressed||kb.rightArrowKey.isPressed?1:0)-(kb.aKey.isPressed||kb.leftArrowKey.isPressed?1:0);
                input.y=(kb.wKey.isPressed||kb.upArrowKey.isPressed?1:0)-(kb.sKey.isPressed||kb.downArrowKey.isPressed?1:0);
                if(kb.spaceKey.wasPressedThisFrame)jumpBuffer=Time.time+.13f;
            }
            if(input.sqrMagnitude>1) input.Normalize();
            Vector3 planar=ShiftCamera.MovementDirection(input)*MoveSpeed;
            bool grounded=Controller.isGrounded;
            if(grounded)
            {
                groundGrace=Time.time+.12f;
                if(vertical<0) vertical=-2f;
                lastGroundPosition=transform.position;
                if(standingOn)
                {
                    Vector3 now=standingOn.TransformPoint(standingLocal);
                    Vector3 delta=now-standingWorld;
                    if(delta.magnitude<4f) Controller.Move(delta);
                }
            }
            if(jumpBuffer>Time.time && groundGrace>Time.time)
            { vertical=9f; jumpBuffer=0;groundGrace=0;standingOn=null;ShiftAudio.Play(ShiftSound.Jump); }
            vertical-=24f*Time.deltaTime;
            Velocity=planar+Vector3.up*vertical;
            var flags=Controller.Move(Velocity*Time.deltaTime);
            if((flags&CollisionFlags.Above)!=0 && vertical>0)vertical=0;
            if(Controller.isGrounded)
            {
                if(Physics.Raycast(transform.position+Vector3.up*.3f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore))
                { standingOn=hit.transform;standingLocal=standingOn.InverseTransformPoint(transform.position);standingWorld=transform.position; }
            }
            else standingOn=null;
            moveAmount=Mathf.Lerp(moveAmount,input.magnitude,Time.deltaTime*12f);
            if(planar.sqrMagnitude>.1f && !IsAiming && !charging)facing=planar.normalized;
            if(facing.sqrMagnitude>.1f)visualRoot.rotation=Quaternion.Slerp(visualRoot.rotation,Quaternion.LookRotation(facing),Time.deltaTime*17f);
        }
        void HandleCombat()
        {
            var mouse=Mouse.current;
            if(mouse==null)return;
            IsAiming=mouse.rightButton.isPressed;
            var cam=Camera.main;
            if(cam)
            {
                Ray ray=cam.ScreenPointToRay(mouse.position.ReadValue());
                Plane plane=new Plane(Vector3.up,transform.position+Vector3.up*.9f);
                if(plane.Raycast(ray,out float distance))
                {var aim=ray.GetPoint(distance)-transform.position;aim.y=0;if(aim.sqrMagnitude>.2f)AimDirection=aim.normalized;}
            }
            if(IsAiming || charging)facing=AimDirection;
            if(mouse.leftButton.wasPressedThisFrame)
            {charging=true;chargeStart=Time.time;chargeReadySound=false;chargeStartSound=false;}
            if(charging && mouse.leftButton.wasReleasedThisFrame)
            {
                bool heavy=Time.time-chargeStart>=.45f;float strength=Charge01;
                CancelCharge();Attack(heavy,strength);
            }
            DrawAim(IsAiming||charging);
        }
        public bool Attack(bool heavy=false,float charge=1f)
        {
            if(!game || game.Paused || Time.time<attackReady[CurrentIndex])return false;
            if(charging)CancelCharge();
            attackReady[CurrentIndex]=Time.time+Definition.AttackInterval*(heavy?1.25f:1);
            LastAttackWasHeavy=heavy;
            attackDuration=heavy?(CurrentIndex==0?.64f:.54f):.26f;
            attackAnim=attackDuration;
            facing=AimDirection;
            visualRoot.rotation=Quaternion.LookRotation(facing);
            float damage=WeaponDamage*(heavy?Mathf.Lerp(1.5f,2.3f,Mathf.Clamp01(charge)):1f);
            float range=Definition.Range+(heavy&&CurrentIndex<3?.65f:0f);
            if(CurrentIndex<3)
            {
                bool hitAny=false;
                foreach(var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    if(!(behaviour is IShiftDamageable target) || !target.IsAlive || behaviour.gameObject==gameObject)continue;
                    Vector3 delta=behaviour.transform.position-transform.position;delta.y=0;
                    if(delta.magnitude>range+.45f || (delta.magnitude>.6f && Vector3.Dot(delta.normalized,facing)<(heavy?-.2f:.15f)))continue;
                    if(Physics.Linecast(transform.position+Vector3.up,behaviour.transform.position+Vector3.up*.7f,out var wall,~0,QueryTriggerInteraction.Ignore)
                        && !wall.transform.IsChildOf(behaviour.transform) && wall.transform!=behaviour.transform && !wall.transform.IsChildOf(transform))continue;
                    target.ReceiveDamage(damage,transform.position,heavy);hitAny=true;
                }
                ShiftVisual.Slash(transform.position+Vector3.up*.9f,facing,Definition.Color,range,heavy);
                ShiftAudio.Play(heavy?ShiftSound.HeavyRelease:hitAny?ShiftSound.Hit:ShiftSound.Swing);
            }
            else
            {
                ShiftProjectile.Fire(transform.position+Vector3.up*1.05f+facing*.55f,facing,damage,range,CurrentIndex==3?24f:16f,Definition.Color,false,heavy,CurrentIndex);
                ShiftAudio.Play(heavy?ShiftSound.HeavyRelease:ShiftSound.Shot);
            }
            if(heavy)
            {
                Vector3 source=weapons[CurrentIndex]?weapons[CurrentIndex].position:transform.position+Vector3.up;
                ShiftVisual.Burst(source,Color.Lerp(Definition.Color,Color.white,.35f),14);
                ShiftVisual.Shockwave(transform.position+Vector3.up*.05f,Definition.Color,.95f);
                if(Camera.main&&Camera.main.TryGetComponent<ShiftCamera>(out var camera))camera.Shake(.055f);
            }
            return true;
        }
        public bool UseAbility()
        {
            if(!game || game.Paused || game.Won)return false;
            if(Cooldowns[CurrentIndex]>.01f){game.Toast("技能冷却中 / Ability is cooling down");ShiftAudio.Play(ShiftSound.Deny);return false;}
            bool success=false;
            if(CurrentHero==HeroId.Tempo)success=game.RewindPrevious();
            else
            {
                ScanInteractions();
                if(nearbyAbility is IAbilityTarget target && target.RequiredHero==CurrentHero)success=target.TryActivate(this);
                else {game.Toast(nearbyAbility is IAbilityTarget other?"需要 "+ShiftGameController.Heroes[(int)other.RequiredHero].Name+" / Switch your hero":"靠近对应元素机关再按 E / Find a matching device");ShiftAudio.Play(ShiftSound.Deny);}
            }
            if(success)
            {
                Cooldowns[CurrentIndex]=Definition.Cooldown;
                ShiftVisual.Burst(transform.position+Vector3.up*.7f,Definition.Color,12);
                ShiftAudio.Play(ShiftSound.Ability);
            }
            return success;
        }
        void ScanInteractions()
        {
            nearbyAbility=null;nearbyInteraction=null;
            float abilityDistance=5f,interactionDistance=3f;bool foundMatching=false;
            foreach(var component in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if(!component.enabled)continue;
                float distance=Vector3.Distance(component.transform.position,transform.position+Vector3.up*.5f);
                if(component is IAbilityTarget ability)
                {
                    bool matches=ability.RequiredHero==CurrentHero;
                    if(distance<=5f && ((matches&&!foundMatching)||(matches==foundMatching&&distance<abilityDistance)))
                    {nearbyAbility=component;abilityDistance=distance;foundMatching=matches;}
                }
                if(component is IShiftInteractable && distance<interactionDistance)
                {nearbyInteraction=component;interactionDistance=distance;}
            }
            if(nearbyInteraction is IShiftInteractable interaction)InteractionHint="F  ·  "+interaction.Hint;
            else if(nearbyAbility is IAbilityTarget target)InteractionHint="E  ·  "+target.Hint;
            else InteractionHint="";
        }
        public void SwitchHero(int index)
        {
            if(index<0||index>4||!models[index])return;
            CancelCharge();ResetPose(CurrentIndex);attackAnim=0;
            models[CurrentIndex].SetActive(false);CurrentIndex=index;models[index].SetActive(true);ResetPose(CurrentIndex);
            ringMat.color=Definition.Color;
            ShiftVisual.Burst(transform.position+Vector3.up*.6f,Definition.Color,7);
            ShiftAudio.Play(ShiftSound.Switch);
            nextScan=0;
        }
        public void Teleport(Vector3 position,bool preserveVelocity=false)
        {
            CancelCharge();
            Controller.enabled=false;transform.position=position;Controller.enabled=true;
            if(!preserveVelocity){vertical=0;Velocity=Vector3.zero;}
            standingOn=null;groundGrace=0;jumpBuffer=0;
        }
        public void GiveInvulnerability(float seconds){invulnerableUntil=Time.time+seconds;}
        public void TakeDamage(float amount)
        {
            if(game.Paused||game.Won||IsInvulnerable)return;
            game.Progress[CurrentIndex].Health=Mathf.Max(0,Health-amount);
            invulnerableUntil=Time.time+.65f;
            ShiftVisual.Burst(transform.position+Vector3.up,new Color(1,.25f,.22f),7);
            ShiftVisual.FloatingText(transform.position+Vector3.up*2,"−"+Mathf.RoundToInt(amount),new Color(1,.3f,.3f));
            ShiftAudio.Play(ShiftSound.Hurt);
            if(Camera.main && Camera.main.TryGetComponent<ShiftCamera>(out var camera))camera.Shake(.14f);
            if(Health<=0)game.Respawn();
        }
        public void Heal(float amount){game.Progress[CurrentIndex].Health=Mathf.Min(MaxHealth,Health+amount);}
        public void AddCoins(int amount){game.Coins+=amount;ShiftAudio.Play(ShiftSound.Coin);}
        public void CancelCharge()
        {
            bool hadCharge=charging;charging=false;chargeReadySound=false;chargeStartSound=false;
            if(chargeEffects)chargeEffects.Hide();
            if(hadCharge)ResetPose(CurrentIndex);
        }
        void OnDisable(){CancelCharge();}
        void OnApplicationFocus(bool focused){if(!focused)CancelCharge();}
        void ResetPose(int index)
        {
            if(rightArms[index]){rightArms[index].localRotation=rightArmBase[index];rightArms[index].localPosition=rightArmPosition[index];}
            if(leftArms[index]){leftArms[index].localRotation=leftArmBase[index];leftArms[index].localPosition=leftArmPosition[index];}
            if(models[index]){models[index].transform.localPosition=Vector3.zero;models[index].transform.localRotation=Quaternion.identity;}
        }
        void UpdateChargeEffects()
        {
            if(!charging||Time.time-chargeStart<.12f){if(chargeEffects)chargeEffects.Hide();return;}
            if(!chargeStartSound){chargeStartSound=true;ShiftAudio.Play(ShiftSound.ChargeStart);}
            if(ChargeReady&&!chargeReadySound){chargeReadySound=true;ShiftAudio.Play(ShiftSound.ChargeReady);}
            if(chargeEffects)chargeEffects.Show(Charge01,Definition.Color,CurrentHero,
                weapons[CurrentIndex]?weapons[CurrentIndex]:rightArms[CurrentIndex],rightArms[CurrentIndex],leftArms[CurrentIndex],visualRoot.forward);
        }
        void Animate()
        {
            attackAnim=Mathf.Max(0,attackAnim-Time.deltaTime);
            float stride=Mathf.Sin(Time.time*MoveSpeed*2.4f)*moveAmount;
            Vector3 right=new Vector3(stride*18,0,0),left=new Vector3(-stride*23,0,0);
            Vector3 rightOffset=Vector3.zero,leftOffset=Vector3.zero,bodyOffset=Vector3.up*Mathf.Abs(stride)*.06f,bodyEuler=Vector3.zero;
            if(charging)
            {
                float amount=Mathf.SmoothStep(0,1,Charge01),pose=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-chargeStart)/.22f));
                float power=Mathf.Lerp(.5f,1,amount)*pose;
                switch(CurrentHero)
                {
                    case HeroId.Shade:
                        right=new Vector3(72,-42,-34)*power;left=new Vector3(38,16,30)*power;
                        bodyEuler=new Vector3(8,-24,0)*power;bodyOffset.y-=.09f*power;break;
                    case HeroId.Halo:
                        right=new Vector3(24,-18,-40)*power;left=new Vector3(-34,0,27)*power;
                        rightOffset.z=-.26f*power;bodyEuler.y=-14*power;bodyOffset.y-=.06f*power;break;
                    case HeroId.Iris:
                        right=new Vector3(32,-33,-42)*power;left=new Vector3(-38,34,25)*power;
                        rightOffset.z=-.36f*power;leftOffset.z=.12f*power;bodyEuler.y=-25*power;bodyOffset.y-=.08f*power;break;
                    case HeroId.Flora:
                        right=new Vector3(-82,0,-14)*power;left=new Vector3(-72,20,53)*power;
                        rightOffset.z=.16f*power;leftOffset.z=-.27f*power;bodyEuler.y=-16*power;break;
                    case HeroId.Tempo:
                        right=new Vector3(-78,26,-23)*power;left=new Vector3(-78,-26,23)*power;
                        bodyOffset.y+=.04f*power;break;
                }
                if(ChargeReady)bodyOffset.y+=Mathf.Sin(Time.time*28)*.012f;
            }
            else if(attackAnim>0)
            {
                float phase=1-attackAnim/attackDuration;
                float strike=Mathf.Sin(Mathf.Pow(phase,LastAttackWasHeavy?.6f:1f)*Mathf.PI);
                float strength=LastAttackWasHeavy?1.5f:1;
                right=new Vector3(-95*strike*strength,0,-25*strike);left=new Vector3(-30*strike,0,15*strike);
                switch(CurrentHero)
                {
                    case HeroId.Shade:bodyEuler.y=32*strike*strength;right.y=35*strike;break;
                    case HeroId.Halo:rightOffset.z=.33f*strike*strength;bodyOffset.z=.11f*strike*strength;break;
                    case HeroId.Iris:rightOffset.z=.42f*strike*strength;leftOffset.z=.2f*strike;bodyEuler.y=16*strike;break;
                    case HeroId.Flora:
                        right=new Vector3(-82,0,-14)*strike;left=new Vector3(-40,-25,15)*strike;
                        leftOffset.z=.2f*strike*strength;bodyOffset.z=-.09f*strike*strength;break;
                    case HeroId.Tempo:
                        right=new Vector3(-95,22,-28)*strike;left=new Vector3(-95,-22,28)*strike;
                        bodyOffset.z=-.1f*strike*strength;break;
                }
            }
            if(rightArms[CurrentIndex]){rightArms[CurrentIndex].localRotation=rightArmBase[CurrentIndex]*Quaternion.Euler(right);rightArms[CurrentIndex].localPosition=rightArmPosition[CurrentIndex]+rightOffset;}
            if(leftArms[CurrentIndex]){leftArms[CurrentIndex].localRotation=leftArmBase[CurrentIndex]*Quaternion.Euler(left);leftArms[CurrentIndex].localPosition=leftArmPosition[CurrentIndex]+leftOffset;}
            if(rightLegs[CurrentIndex])rightLegs[CurrentIndex].localRotation=rightLegBase[CurrentIndex]*Quaternion.Euler(-stride*33f,0,0);
            if(leftLegs[CurrentIndex])leftLegs[CurrentIndex].localRotation=leftLegBase[CurrentIndex]*Quaternion.Euler(stride*33f,0,0);
            models[CurrentIndex].transform.localPosition=bodyOffset;models[CurrentIndex].transform.localRotation=Quaternion.Euler(bodyEuler);
            if(groundRing)groundRing.localRotation=Quaternion.Euler(0,Time.time*18,0);
        }
        void DrawAim(bool show)
        {
            aimLine.enabled=aimRing.enabled=show;
            if(!show)return;
            Color color=Definition.Color;aimLine.startColor=aimLine.endColor=color;aimRing.startColor=aimRing.endColor=color;
            Vector3 origin=transform.position+Vector3.up*.12f;
            float range=Definition.Range;
            if(CurrentIndex<3)
            {
                aimLine.positionCount=22;
                for(int i=0;i<22;i++){float a=Mathf.Lerp(-65,65,i/21f);aimLine.SetPosition(i,origin+Quaternion.AngleAxis(a,Vector3.up)*AimDirection*range);}
                aimRing.positionCount=3;aimRing.SetPosition(0,origin+Quaternion.AngleAxis(-65,Vector3.up)*AimDirection*range);aimRing.SetPosition(1,origin);aimRing.SetPosition(2,origin+Quaternion.AngleAxis(65,Vector3.up)*AimDirection*range);
            }
            else
            {
                Vector3 end=origin+AimDirection*range;
                if(Physics.Raycast(transform.position+Vector3.up,AimDirection,out var hit,range,~0,QueryTriggerInteraction.Ignore))end=hit.point+Vector3.down*.88f;
                aimLine.positionCount=2;aimLine.SetPosition(0,origin);aimLine.SetPosition(1,end);
                aimRing.positionCount=25;
                for(int i=0;i<25;i++){float a=i/24f*Mathf.PI*2;aimRing.SetPosition(i,end+new Vector3(Mathf.Cos(a)*.4f,0,Mathf.Sin(a)*.4f));}
            }
        }
        static Transform FindPart(Transform root,string name)
        { foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name||t.name.StartsWith(name+"."))return t;return null; }
        static GameObject CreateFallback(int index,Transform parent)
        {
            Color color=ShiftGameController.Heroes[index].Color;
            var root=new GameObject("Traveler");root.transform.SetParent(parent,false);
            ShiftVisual.Part("Coat",PrimitiveType.Capsule,root.transform,new Vector3(0,.95f,0),new Vector3(.65f,.6f,.48f),color);
            ShiftVisual.Part("Head",PrimitiveType.Sphere,root.transform,new Vector3(0,1.62f,0),new Vector3(.62f,.62f,.58f),new Color(1,.81f,.63f));
            ShiftVisual.Part("Hair",PrimitiveType.Sphere,root.transform,new Vector3(0,1.79f,-.04f),new Vector3(.65f,.39f,.6f),color*.65f);
            ShiftVisual.Part("EyeL",PrimitiveType.Sphere,root.transform,new Vector3(-.12f,1.65f,.27f),new Vector3(.085f,.12f,.04f),new Color(.08f,.1f,.17f));
            ShiftVisual.Part("EyeR",PrimitiveType.Sphere,root.transform,new Vector3(.12f,1.65f,.27f),new Vector3(.085f,.12f,.04f),new Color(.08f,.1f,.17f));
            foreach(int side in new[]{-1,1})
            {
                var arm=new GameObject(side<0?"ArmL":"ArmR");arm.transform.SetParent(root.transform,false);arm.transform.localPosition=new Vector3(side*.36f,1.27f,0);
                ShiftVisual.Part("Sleeve",PrimitiveType.Capsule,arm.transform,new Vector3(0,-.2f,0),new Vector3(.23f,.28f,.23f),color);
                ShiftVisual.Part("Hand",PrimitiveType.Sphere,arm.transform,new Vector3(0,-.46f,.02f),Vector3.one*.22f,new Color(1,.8f,.61f));
                var leg=new GameObject(side<0?"LegL":"LegR");leg.transform.SetParent(root.transform,false);leg.transform.localPosition=new Vector3(side*.17f,.58f,0);
                ShiftVisual.Part("Boot",PrimitiveType.Capsule,leg.transform,new Vector3(0,-.22f,0),new Vector3(.25f,.28f,.28f),new Color(.12f,.16f,.23f));
                if(side>0)
                {
                    var weapon=ShiftVisual.Part("Weapon",PrimitiveType.Cube,arm.transform,new Vector3(.04f,-.2f,.34f),new Vector3(index==0?.3f:.12f,index==2?1.65f:.9f,.1f),new Color(.77f,.86f,.93f));
                    weapon.transform.localRotation=Quaternion.Euler(25,0,-10);
                }
            }
            return root;
        }
    }

    public sealed class ShiftCamera : MonoBehaviour
    {
        public Transform Target;
        // Fixed orthographic view: 35-degree downward pitch, no horizontal rotation.
        public static readonly Quaternion ViewRotation=Quaternion.Euler(35f,0f,0f);
        static readonly Vector3 Offset=ViewRotation*(Vector3.back*22f);
        public static Vector3 MovementDirection(Vector2 input)=>new Vector3(input.x,0,input.y);
        public static Vector2 MovementInput(Vector3 worldDirection)
        {return new Vector2(worldDirection.x,worldDirection.z);}
        float shake;
        bool first=true;
        void Awake()
        {var cam=GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=10.2f;cam.nearClipPlane=.1f;cam.farClipPlane=250f;cam.backgroundColor=new Color(.075f,.11f,.21f);}
        public void Shake(float value){shake=Mathf.Max(shake,value);}
        void LateUpdate()
        {
            if(!Target)return;
            Vector3 focus=Target.position+Vector3.up*.8f;
            Vector3 position=focus+Offset;
            transform.position=first?position:Vector3.Lerp(transform.position,position,1-Mathf.Exp(-13f*Time.unscaledDeltaTime));
            transform.rotation=ViewRotation;
            if(shake>0){transform.position+=UnityEngine.Random.insideUnitSphere*shake;shake=Mathf.Max(0,shake-Time.unscaledDeltaTime*.8f);}
            first=false;
        }
    }
}
