using System.Collections.Generic;
using UnityEngine;

namespace OrbitSalvage
{
    // Orthographic sprite stage. SpriteRenderer instances are pooled and reused between frames.
    [DisallowMultipleComponent]
    public sealed class SalvageGame : MonoBehaviour, IBridge
    {
        [Header("Playtesting")]
        [Range(1, Flight.Count)] public int startingSector = 1;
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
        AudioSource speaker, motor, result, music;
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
            music = Channel(0);
            music.loop = true;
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
            AudioClip score;
            if (clips.TryGetValue("ion-drift",out score)) {
                music.clip=score;
                music.Play();
            }
            MixAudio();
            game.sector = Mathf.Clamp(startingSector,1,Flight.Count)-1;
            game.mapFirst=game.sector-game.sector%Flight.PageSize;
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
            if (game.audioOpen || Input.GetKeyDown(KeyCode.V)) {
                steering=false;
                if (game.audioOpen) MixerInput(); else game.Action("audio");
                MixAudio(); Paint(); return;
            }
            if (Input.GetKeyDown(KeyCode.M)) game.Action("mute");
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)) game.Action("back");
            else if (Input.GetKeyDown(KeyCode.T)) game.Action(game.state==Flight.Briefing ? "hideTip" : "lesson");
            else if (Input.GetKeyDown(KeyCode.E)) game.Action("power");
            else if (Input.GetKeyDown(KeyCode.H)) game.Action("hangar");
            else if (Input.GetKeyDown(KeyCode.F)) game.Action("guide");
            else if (Input.GetKeyDown(KeyCode.R)) game.Action("restart");
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) game.Action("go");
            else if (Input.GetMouseButtonDown(1) && game.state==Flight.Playing) game.Toggle();
            if (game.state==Flight.Hangar) {
                for (int i=0;i<8;i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) game.Equip(i);
            } else if (game.state==Flight.Guide) {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) game.Action("prev");
                if (Input.GetKeyDown(KeyCode.RightArrow)) game.Action("next");
            } else if (game.state==Flight.Briefing) {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) game.Action("left");
                if (Input.GetKeyDown(KeyCode.RightArrow)) game.Action("right");
            } else if (game.state==Flight.Home || game.state==Flight.Map) {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) game.Action("left");
                if (Input.GetKeyDown(KeyCode.RightArrow)) game.Action("right");
                int offset=game.state==Flight.Map ? game.mapFirst : 0;
                for (int i=0;i<Flight.PageSize;i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) game.Start(offset+i);
            }
            if (Input.GetMouseButtonDown(0)) {
                // Refresh hover rectangles in the same frame as the click.
                Paint();
                steering=!game.Click() && game.state==Flight.Playing && game.pointerY>84 && game.pointerY<630;
            }
            if (!Input.GetMouseButton(0) || game.state!=Flight.Playing || game.audioOpen) steering=false;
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
                steering=false; slider=0;
                if (game.audioOpen) game.SaveVolumes();
                if (music!=null) music.Pause();
                if (game.state==Flight.Playing && game.underway) game.state=Flight.Paused;
                StopAudio();
            } else if (music!=null) music.UnPause();
        }

        int slider = 0, selected = 1;

        void VolumeRow(int row, int level, int y, string label, string color)
        {
            double knob=396+4.88*level;
            game.Txt(label,396,y-42,24,selected==row ? color : Flight.White);
            game.Txt(level+"%",884,y-42,22,color,1,2);
            game.Tile(640,y,488,10,Flight.Dim);
            if (level>0) game.Tile((knob+396)*.5,y,knob-396,10,color);
            game.Pic("dot",knob,y,32,32,0,color);
            game.Pic("dot",knob,y,17,17,0,Flight.White);
        }

        void PaintMixer()
        {
            game.hover=""; game.focus=-1; game.jx=game.jy=0;
            game.Pic("sky",640,360,1280,720);
            game.Tile(640,360,1280,720,Flight.Ink,.52);
            game.Tile(640,360,632,540,Flight.Dim,1,"panel");
            game.Tile(640,360,628,536,"091830",1,"panel");
            game.Pic("emblem",414,154,39,39,game.age*.15,Flight.Aqua);
            game.Txt("Audio mix",452,154,38);
            game.Mini(game.muted ? "UNMUTE" : "MUTE ALL","mute",817,154,136);
            game.Txt("ION DRIFT   /   ORIGINAL SCORE",396,210,16,Flight.Aqua,1);
            VolumeRow(1,game.musicLevel,310,"Music",Flight.Aqua);
            VolumeRow(2,game.sfxLevel,414,"SFX",Flight.Gold);
            game.Button("Test SFX","test",505,511,218);
            game.Button("Done","audio",773,511,218,true);
            game.Txt("Drag or use arrow keys    /    M mute    /    V close",640,578,15,Flight.Soft,1,1);
        }

        void ChangeLevel(int row, int value)
        {
            selected=row;
            game.SetVolume(row==1 ? "music" : "sfx", value);
        }

        void MixerInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.V)) {
                game.Action("audio"); slider=0; return;
            }
            if (Input.GetKeyDown(KeyCode.M)) game.Action("mute");
            if (Input.GetKeyDown(KeyCode.UpArrow)) selected=1;
            if (Input.GetKeyDown(KeyCode.DownArrow)) selected=2;
            int step=Input.GetKeyDown(KeyCode.LeftArrow) ? -5 : (Input.GetKeyDown(KeyCode.RightArrow) ? 5 : 0);
            if (step!=0) {
                ChangeLevel(selected,(selected==1 ? game.musicLevel : game.sfxLevel)+step);
                game.SaveVolumes();
            }
            if (Input.GetMouseButtonDown(0)) {
                Paint();
                if (game.Over(640,310,530,62)) slider=1;
                else if (game.Over(640,414,530,62)) slider=2;
                else if (game.hover=="test") game.Cue("hook");
                else if (game.hover!="") game.Click();
            }
            if (slider!=0) {
                ChangeLevel(slider,Mathf.RoundToInt(((float)game.pointerX-396)/4.88f));
                if (!Input.GetMouseButton(0)) {
                    slider=0;
                    game.SaveVolumes();
                }
            }
        }

        void Paint()
        {
            used=0;
            captions.Clear();
            if (game.audioOpen) PaintMixer(); else game.Render();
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

        void OnDisable()
        {
            StopAudio();
            if (music!=null) music.Pause();
            if (game.audioOpen) game.SaveVolumes();
        }
        void OnEnable() { if (focused && music!=null) music.UnPause(); }

        void MixAudio()
        {
            if (!focused) return;
            float gain=(float)game.EffectsGain();
            speaker.volume=result.volume=gain;
            music.volume=game.muted || game.musicLevel==0 ? 0 :
                Mathf.MoveTowards(music.volume,(float)game.MusicGain(),Time.unscaledDeltaTime*2);
            if (motor.clip==null) return;
            float target = gain*(float)game.EngineLevel();
            if (gain==0 || game.audioOpen) motor.volume=0;
            if (target>0 && !motor.isPlaying) motor.Play();
            motor.volume = Mathf.MoveTowards(motor.volume,target,Time.unscaledDeltaTime*2.8f);
            motor.pitch = Mathf.MoveTowards(motor.pitch,(float)game.EnginePitch(),Time.unscaledDeltaTime*3);
            if (target==0 && motor.volume==0 && motor.isPlaying) motor.Stop();
        }

        public void Sound(string id)
        {
            AudioClip clip;
            if (!focused || !clips.TryGetValue(id,out clip)) return;
            speaker.volume=result.volume=(float)game.EffectsGain();
            if (game.audioOpen || id=="launch" || game.state==Flight.Paused || game.state==Flight.Home || game.state==Flight.Map)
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
            if (key=="mute" && value==1) { StopAudio(); music.volume=0; }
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
