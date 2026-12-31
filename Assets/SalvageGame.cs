using System.Collections.Generic;
using UnityEngine;

namespace OrbitSalvage
{
    // Orthographic sprite stage. SpriteRenderer instances are pooled and reused between frames.
    [DisallowMultipleComponent]
    public sealed class SalvageGame : MonoBehaviour, IBridge
    {
        [Header("Playtesting")]
        [Range(1, 6)] public int startingSector = 1;
        public bool skipTitle = false;

        readonly Flight game = new Flight();
        readonly Dictionary<string,Sprite> sprites = new Dictionary<string,Sprite>();
        readonly Dictionary<string,Color> palette = new Dictionary<string,Color>();
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        readonly List<Caption> captions = new List<Caption>(40);
        readonly Font[] fonts = new Font[3];
        int used;
        Camera sceneCamera;
        AudioSource speaker, motor, result;
        bool focused = true;
        GUIStyle style;
        float scale, left, top;
        bool steering;

        struct Caption
        {
            public string text;
            public float x,y;
            public int size,font,align;
            public Color color;
        }

        void Awake()
        {
            var cameraObject = new GameObject("Flight camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(6.4f,3.6f,-10);
            sceneCamera = cameraObject.AddComponent<Camera>();
            sceneCamera.orthographic = true;
            sceneCamera.orthographicSize = 3.6f;
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = new Color32(3,8,21,255);
            cameraObject.AddComponent<AudioListener>();
            speaker = Channel(.8f);
            result = Channel(.8f);
            motor = Channel(0);
            motor.loop = true;
            fonts[0] = Resources.Load<Font>("SpaceGrotesk_700Bold");
            fonts[1] = Resources.Load<Font>("DMMono_400Regular");
            fonts[2] = Resources.Load<Font>("Montserrat_700Bold_Italic");
            foreach (var image in Resources.LoadAll<Texture2D>("")) {
                var s = Sprite.Create(image, new Rect(0,0,image.width,image.height), new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                s.name = image.name;
                sprites[image.name] = s;
            }
            foreach (var sound in Resources.LoadAll<AudioClip>("")) clips[sound.name]=sound;
            AudioClip engine;
            if (clips.TryGetValue("engine",out engine)) motor.clip = engine;
            game.Init(this);
            game.sector = Mathf.Clamp(startingSector,1,6)-1;
            if (skipTitle) game.Start(game.sector);
            Resize();
            Paint();
        }

        void Resize()
        {
            int w=Mathf.Max(1,Screen.width), h=Mathf.Max(1,Screen.height);
            scale=Mathf.Min(w/1280f,h/720f);
            left=(w-1280*scale)*.5f;
            top=(h-720*scale)*.5f;
            sceneCamera.rect=new Rect(left/w,top/h,1280*scale/w,720*scale/h);
            sceneCamera.aspect=16f/9f;
        }

        void Update()
        {
            Resize();
            Vector3 mouse=Input.mousePosition;
            game.pointerX=(mouse.x-left)/scale;
            game.pointerY=(Screen.height-mouse.y-top)/scale;
            if (Input.GetKeyDown(KeyCode.M)) game.Action("mute");
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)) game.Action("back");
            else if (Input.GetKeyDown(KeyCode.R)) game.Action("restart");
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) game.Action("go");
            else if (Input.GetMouseButtonDown(1) && game.state==Flight.Playing) game.Toggle();
            if (game.state==Flight.Home || game.state==Flight.Map) {
                for (int i=0;i<Flight.Count;i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) game.Start(i);
            }
            if (Input.GetMouseButtonDown(0)) {
                // Refresh hover rectangles in the same frame as the click.
                Paint();
                steering=!game.Click() && game.state==Flight.Playing && game.pointerY>84 && game.pointerY<630;
            }
            if (!Input.GetMouseButton(0) || game.state!=Flight.Playing) steering=false;
            double x=0, y=0;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y--;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y++;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x--;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x++;
            bool stop=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (steering) {
                double dx=game.pointerX-game.tug.x, dy=game.pointerY-game.tug.y;
                x=(dx*4-game.tug.vx)/155; y=(dy*4-game.tug.vy)/155;
                if (game.Dist(dx,dy)<15) stop=true;
            }
            game.Advance(Time.unscaledDeltaTime,x,y,stop);
            MixAudio();
            Paint();
        }

        void OnApplicationFocus(bool active)
        {
            focused=active;
            if (!active) {
                steering=false;
                if (game.state==Flight.Playing && game.underway) game.state=Flight.Paused;
                StopAudio();
            }
        }

        void Paint()
        {
            used=0;
            captions.Clear();
            game.Render();
            for (int i=used;i<pool.Count;i++) pool[i].enabled=false;
        }

        Color ColorOf(string hex)
        {
            Color c;
            if (!palette.TryGetValue(hex,out c)) {
                ColorUtility.TryParseHtmlString("#"+hex,out c);
                palette[hex]=c;
            }
            return c;
        }

        public void Draw(string id, double x, double y, double width, double height, double angle, string tint, double opacity)
        {
            Sprite sprite=sprites[id];
            if (used==pool.Count) {
                var obj=new GameObject(id);
                obj.transform.SetParent(transform,false);
                var instance=obj.AddComponent<SpriteRenderer>();
                instance.sortingOrder=used;
                pool.Add(instance);
            }
            var r=pool[used++];
            r.enabled=true;
            if (r.sprite!=sprite) { r.sprite=sprite; r.gameObject.name=id; }
            r.transform.localPosition=new Vector3((float)x/100,7.2f-(float)y/100,0);
            r.transform.localRotation=Quaternion.Euler(0,0,(float)-angle*Mathf.Rad2Deg);
            r.transform.localScale=new Vector3((float)width/sprite.rect.width,(float)height/sprite.rect.height,1);
            var color=ColorOf(tint);
            color.a=(float)opacity;
            r.color=color;
        }

        public void Label(string text, double x, double y, int size, int font, string color, int align)
        {
            captions.Add(new Caption { text=text,x=(float)x,y=(float)y,size=size,font=font,color=ColorOf(color),align=align });
        }

        void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint || scale<=0) return;
            if (style==null) style=new GUIStyle { wordWrap=false, clipping=TextClipping.Overflow, richText=false };
            // Draw black bars explicitly for game views wider or taller than 16:9.
            Color previous=GUI.color;
            GUI.color=Color.black;
            if(left>0) {
                GUI.DrawTexture(new Rect(0,0,left,Screen.height),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width-left,0,left,Screen.height),Texture2D.whiteTexture);
            }
            if(top>0) {
                GUI.DrawTexture(new Rect(0,0,Screen.width,top),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,Screen.height-top,Screen.width,top),Texture2D.whiteTexture);
            }
            GUI.color=Color.white;
            foreach (var c in captions) {
                style.font=fonts[c.font];
                style.fontSize=Mathf.Max(1,Mathf.RoundToInt(c.size*scale));
                style.normal.textColor=c.color;
                style.alignment=c.align==0 ? TextAnchor.MiddleLeft : c.align==1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
                GUI.Label(new Rect(left+(c.x-640*c.align)*scale,top+(c.y-c.size)*scale,1280*scale,2*c.size*scale),c.text,style);
            }
            GUI.color=previous;
        }

        AudioSource Channel(float gain)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = gain;
            return source;
        }

        void StopAudio()
        {
            if (speaker==null) return;
            speaker.Stop();
            result.Stop();
            motor.Stop();
            motor.volume=0;
        }

        void OnDisable() { StopAudio(); }

        void MixAudio()
        {
            if (!focused || game.muted || motor.clip==null) return;
            float target = .8f*(float)game.EngineLevel();
            if (target>0 && !motor.isPlaying) motor.Play();
            motor.volume = Mathf.MoveTowards(motor.volume,target,Time.unscaledDeltaTime*2.8f);
            motor.pitch = Mathf.MoveTowards(motor.pitch,(float)game.EnginePitch(),Time.unscaledDeltaTime*3);
            if (target==0 && motor.volume==0 && motor.isPlaying) motor.Stop();
        }

        public void Sound(string id)
        {
            AudioClip clip;
            if (!focused || !clips.TryGetValue(id,out clip)) return;
            if (id=="launch" || game.state==Flight.Paused || game.state==Flight.Home || game.state==Flight.Map)
                StopAudio();
            // Let the impact or delivery transient come through before the result.
            if (id=="win" || id=="fail") {
                result.clip=clip;
                result.PlayDelayed(id=="win" ? .26f : .19f);
            } else speaker.PlayOneShot(clip);
        }
        public int Read(string key) { return PlayerPrefs.GetInt("OrbitSalvage.v1."+key,0); }
        public void Store(string key,int value)
        {
            if (key=="mute" && value==1) StopAudio();
            PlayerPrefs.SetInt("OrbitSalvage.v1."+key,value);
            PlayerPrefs.Save();
        }
        void OnDestroy()
        {
            foreach (var s in sprites.Values) Destroy(s);
            if (sceneCamera!=null) Destroy(sceneCamera.gameObject);
        }
    }
}
