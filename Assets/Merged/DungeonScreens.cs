using UnityEngine;

public sealed partial class MergedDungeon
{
    public FallRush fallRush=new();
    Font font;
    GUIStyle label;
    Material wave;
    RenderTexture frame;
    bool atBoss;
    void Finish()
    {
        if(finished)return;
        finished=true;
        ended=Time.unscaledTime;
        atBoss=InNest;
        if(!bossTest){coins+=Run.SaleGold;Save();}
        var previousTarget=arena.view.targetTexture;
        frame=new RenderTexture(Screen.width,Screen.height,24){wrapMode=TextureWrapMode.Clamp};
        try
        {
            arena.view.targetTexture=frame;
            arena.view.Render();
        }
        finally { arena.view.targetTexture=previousTarget; }
        Controls(false);
        wave=new Material(ripple);
    }
    void ReleaseScreen()
    {
        if(!frame)return;
        frame.Release();Destroy(frame);Destroy(wave);
        frame=null;
    }
    void OnDestroy()
    {
        ReleaseScreen();
        ReleaseAbyss();
        ReleaseBasket();
        if(atlas)Destroy(atlas);
        ClearWeb();
        ClearSlime();
        if(slimeArt){Destroy(slimeArt.texture);Destroy(slimeArt);}
        if(silkSprite){Destroy(silkSprite.texture);Destroy(silkSprite);}
        if(font)Destroy(font);
        if(postTop)Destroy(postTop);
        if(postBody)Destroy(postBody);
        if(aperture){Destroy(aperture.texture);Destroy(aperture);}
    }
    void DrawEquipmentBar(float w,float h)
    {
        bool pad=DungeonInput.Pad;
        float left=w*.5f-165,top=h-84;
        void Fill(float x,float y,float width,float height,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Key(float x,float y,string value,int width=48,int height=24)
        {
            float l=x-width*.5f;
            var ink=new Color(.06f,.045f,.06f,.98f);
            Fill(l-2,y,width+4,height,ink);
            Fill(l,y-2,width,height+4,ink);
            Fill(l,y,width,height,new Color(.6f,.5f,.39f));
            Fill(l+2,y+2,width-4,height-5,new Color(.16f,.13f,.13f));
            label.fontSize=height==24?15:12;
            GUI.Label(new Rect(l,y-1,width,height),value,label);
        }
        for(int i=0;i<4;i++)
        {
            float x=left+i*66;
            bool selected=i==Run.SelectedSlot;
            var icon=Run.SlotIcon(i);
            DungeonArt.Draw(selected?"SlotSelected":"SlotNormal",new Rect(x,top,60,60),14);
            if(icon!=null)DungeonArt.Draw(icon,new Rect(x+10,top+10,40,40));
            if(Run.CharmIcon(i) is string charm)
            {
                DungeonArt.Draw(charm,new Rect(x+30,top+3,26,26));
                Key(x+49,top+43,Run.Durability(i).ToString(),26,18);
            }
            if(!pad)Key(x+8,top-5,(i+1).ToString(),18,18);
            if(Run.SlotAt(i)==Expedition.Quick.Potion)Key(x+49,top+43,Run.PotionCount.ToString(),26,18);
            if(selected)Fill(x+12,top+64,36,3,new Color(1,.78f,.39f));
        }
        Key(left-36,top+18,pad?"X":"LMB");
        Fill(left+266,top+3,2,54,new Color(.88f,.75f,.54f,.8f));
        DungeonArt.Draw("SlotNormal",new Rect(left+275,top,60,60),14);
        DungeonArt.Draw("Lasso",new Rect(left+285,top+10,40,40));
        Key(left+371,top+18,pad?"A":"RMB");
        DungeonArt.Draw("Backpack",new Rect(w-82,h-78,56,56));
        Key(w-54,h-108,pad?"RT":"I",36);
    }

    bool showingTitle,descending;
    GUIStyle startPrompt;
    static bool StartPressed()
    {
        if(UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame==true)return true;
        foreach(var device in UnityEngine.InputSystem.InputSystem.devices)
        {
            if(!(device is UnityEngine.InputSystem.Gamepad || device is UnityEngine.InputSystem.Mouse))continue;
            foreach(var control in device.allControls)
                if(control is UnityEngine.InputSystem.Controls.ButtonControl button &&
                   !button.synthetic && button.wasPressedThisFrame)return true;
        }
        return false;
    }
    float titleTravel,descent;
    void UpdateTitle()
    {
        if(!descending && StartPressed())
            descending=true;
        float dt=Time.deltaTime;
        if(descending)descent=Mathf.Min(1,descent+dt/1.65f);
        titleTravel+=dt*(2.1f+12*descent);
        if(!descending)titleTravel=Mathf.Repeat(titleTravel,4);
        Follow();
        var cameraTransform=arena.view.transform;
        cameraTransform.position+=Vector3.back*13*(1-Mathf.SmoothStep(0,1,descent));
        if(descent<1)return;
        showingTitle=false;
        Controls(true);
    }
    void DrawTitle()
    {
        float w=Screen.width,h=Screen.height;
        var tint=GUI.color;
        var matrix=GUI.matrix;
        GUI.color=new Color(.042f,.025f,.038f,1-Mathf.SmoothStep(0,1,(descent-.23f)/.48f));
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        var wall=course.sprite.texture;
        // Move each course up and out. Stop feeding new courses on the way to the surface.
        int front=Mathf.FloorToInt(titleTravel);
        for(int i=front-14;i<=front;i++)
        {
            float age=titleTravel-i;
            float size=h*.27f*Mathf.Exp(.205f*age);
            float light=Mathf.Lerp(.18f,1,age/9);
            float alpha=Mathf.Clamp01(age)*Mathf.Clamp01(14-age)*
                Mathf.Clamp01((age-descent*descent*19+1)*.75f);
            if(alpha<=0)continue;
            GUI.color=new Color(light,light,light,alpha);
            var center=new Vector2(w*.5f,h*.5f);
            GUIUtility.RotateAroundPivot((i&3)*90,center);
            GUI.DrawTexture(new Rect(center.x-size/2,center.y-size/2,size,size),wall,
                ScaleMode.StretchToFill,true,1,Color.white,0,size*.5f);
            GUI.matrix=matrix;
        }
        float logoAlpha=1-Mathf.SmoothStep(0,1,descent*3.6f);
        if(logoAlpha>0)
        {
            float width=Mathf.Min(w*.74f,h*.94f)*(1+.4f*descent);
            float height=width*titleLogo.height/titleLogo.width;
            var rect=new Rect((w-width)/2,(h-height)/2-h*descent*.38f,width,height);
            GUI.color=new Color(1,1,1,logoAlpha);
            GUI.DrawTexture(rect,titleLogo);
            var prompt=new Rect(0,rect.yMax+h*.035f,w,h*.08f);
            startPrompt??=new GUIStyle(label){fontStyle=FontStyle.Bold};
            startPrompt.fontSize=Mathf.RoundToInt(h*.038f);
            const string text="아무 키나 누르세요";
            GUI.color=new Color(0,0,0,logoAlpha);
            GUI.Label(prompt,text,startPrompt);
            prompt.y-=2;
            GUI.color=new Color(1,.94f,.8f,logoAlpha);
            GUI.Label(prompt,text,startPrompt);
        }
        GUI.color=tint;
    }
    void OnGUI()
    {
        if(!arena || Event.current.type!=EventType.Repaint || (Time.timeScale==0))return;
        if(!showingTitle && hud.Hidden && !finished)return;
        if(falling && !finished && !InWeb)
            fallRush.Draw(speed,target-departure-1,depth-(target-1)*Height);
        if(label==null)
        {
            font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Arial"},26);
            label=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
            label.normal.textColor=Color.white;
        }
        if(showingTitle){DrawTitle();return;}
        var old=GUI.matrix;
        float scale=Mathf.Min(Screen.width/1152f,Screen.height/680f);
        float w=Screen.width/scale,h=Screen.height/scale;
        void Panel(float x,float y,float width,float height)
        {
            if(height>100)
            {
                DungeonArt.Draw("PanelWood",new Rect(x-width/2,y,width,height),18);
                return;
            }
            GUI.color=new Color(.035f,.027f,.049f,.93f);
            GUI.DrawTexture(new Rect(x-width/2,y,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Line(float x,float y,string s,int size=18,bool gold=false)
        {
            label.fontSize=size;
            GUI.color=gold?new Color(1,.8f,.45f):Color.white;
            GUI.Label(new Rect(x-320,y,640,size+14),s,label);
            GUI.color=Color.white;
        }
        void Tag(Vector3 p,string s)
        {
            Vector3 q=arena.view.WorldToScreenPoint(p);
            float x=q.x/scale,y=h-q.y/scale-56;
            Panel(x,y,160,32);Line(x,y,s,17,true);
        }
        float age=Time.unscaledTime-ended;
        if(finished)
        {
            wave.SetFloat("_Phase",age);
            Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),frame,wave);
            if(age<1.1f)return;
        }
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float cx=w/2,cy=h/2;
        if(finished)
        {
            GUI.color=new Color(0,0,0,.46f);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            GUI.color=new Color(.48f,.45f,.48f);
            Panel(cx,cy-190,490,380);
            GUI.color=Color.white;
            Line(cx,cy-158,Run.Dead?"탐험 실패":Run.Won?"어미 처치":atBoss?"둥지 도착":"탐험 종료",32,true);
            Line(cx,cy-98,$"지하 {floor}층      {(int)elapsed/60:00}:{(int)elapsed%60:00}");
            if(bossTest)Line(cx,cy-15,"연습 전투에서는 금화를 얻을 수 없습니다.",18);
            else
            {
                Line(cx,cy-44,$"지상으로 보낸 부산물   {Run.Sent}개");
                Line(cx,cy-2,$"판매 수익   +{Run.SaleGold}금화",24,true);
            }
            Line(cx,cy+48,$"보유 금화   {coins}개");
            Line(cx,cy+117,DungeonInput.Hint("[Enter]","[A]")+(bossTest?"  다시 도전":"  지상으로 돌아가기"),17);
        }
        else if(falling)
        {
            if(InWeb)Line(cx,h-128,DungeonInput.Hint("좌클릭","X")+$" 연타로 거미줄 끊기   {webHits}/{BreakHits}     체력 {Run.Hp}",18,true);
            Line(cx,20,training?"연습 동굴":floor==9?"B9  ·  마지막 갱도":$"↓  B{target}",18,true);
        }
        else
        {
            DrawEquipmentBar(w,h);
            if(nestBoss && nestBoss.isActiveAndEnabled)
            {
                float life=Mathf.Clamp01(1-nestBoss.damageTaken/nestBoss.maxHp);
                Line(cx,12,"굴을 찢는 어미  ·  "+nestBoss.BossPattern,18,true);
                GUI.color=new Color(.13f,.045f,.08f);
                GUI.DrawTexture(new Rect(cx-181,46,362,12),Texture2D.whiteTexture);
                GUI.color=new Color(.84f,.22f,.17f);
                GUI.DrawTexture(new Rect(cx-179,48,358*life,8),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            var board=NearestSign();
            if(board!=null)
                DrawSign(board,w,h,scale);
            else if(training)
            {
                if(arena.RopeDistance>0)Line(cx,h-128,arena.RopeStatus+DungeonInput.Hint("     Space  해제","     B  해제"),17,true);
                else foreach(Transform post in arena.pillars)
                    if(post.gameObject.activeInHierarchy && Vector2.Distance(Pos,post.position)<3)
                    {Tag(post.position,DungeonInput.Hint("우클릭  로프","A  로프"));break;}
            }
            else if(floor==0)
            {
                if(NearShop)Tag(shop.position,DungeonInput.Hint("Tab","Start")+"   상점");
            }
            else
            {
                if(CanSearch)Tag(remains.position,DungeonInput.Hint("E","LT")+"  유해 조사");
                else if(Time.time<until)Line(cx,h-128,message,17,true);
            }
        }
        GUI.matrix=old;
    }
}

