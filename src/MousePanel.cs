using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using SpireAdvisor.Decisions;
using SpireAdvisor.Ui;

namespace AdvisorLink;

public static partial class Bridge {
    static SettingsPanel mousePanel;
    static (bool sl,bool coop,int pace,bool autoOn) lastMouseOptions;

    static void SetupMousePanel(){
        Hook(typeof(SettingsPanel),"Show",nameof(BuildMousePanel));
        Hook(typeof(SettingsPanel),"Tick",post:nameof(RefreshMousePanel));
        Hook(typeof(SettingsPanel),"Dispose",nameof(ReleaseMousePanel));
    }

    static void ReleaseMousePanel(SettingsPanel __instance){
        if(ReferenceEquals(mousePanel,__instance))mousePanel=null;
    }

    // SettingsPanel already refreshes on Show, hotkeys and button presses.
    // The native toggle also rewrites its label directly on click. Refresh
    // after the state changes to restore the co-op label and custom hotkey.
    static void RefreshMousePanel(){
        if(mousePanel?.Visible==true && lastMouseOptions!=(InkEnabled,Coop(),LinkPace(),AutoOn))
            mousePanel.RefreshFromConfig();
    }

    static void BuildMousePanel(SettingsPanel __instance,ScrollContainer ____scroll,float ____scale,List<Action> ____refreshers){
        if(ReferenceEquals(mousePanel,__instance))return;
        if(____scroll.GetChild(0) is not VBoxContainer body)return;
        // Reuse the original button, callback, config persistence and F10 binding.
        var auto=body.GetChildren().OfType<HFlowContainer>()
            .SelectMany(row=>row.GetChildren().OfType<Button>())
            .FirstOrDefault(b=>b.Text.StartsWith("自动爬塔 (",StringComparison.Ordinal) ||
                               b.Text.StartsWith("Auto-Play (",StringComparison.Ordinal));
        if(auto==null)return;

        bool zh=Labels.Chinese;
        var panel=typeof(SettingsPanel);
        var header=AccessTools.Method(panel,"AddSectionHeader")
            .CreateDelegate<Action<Control,string>>(__instance);
        var label=AccessTools.Method(panel,"MakeLabel")
            .CreateDelegate<Func<Control,string,int,Color,bool,Label>>(__instance);
        var choice=AccessTools.Method(panel,"AddChoicePill")
            .CreateDelegate<Action<Control,string,Func<bool>,Action>>(__instance);

        // Put the controls inside the existing scroll area so small windows wrap.
        var top=new VBoxContainer{Name="AdvisorLinkControls",MouseFilter=Control.MouseFilterEnum.Ignore};
        top.AddThemeConstantOverride("separation",(int)(6*____scale));
        body.AddChild(top);
        body.MoveChild(top,0);
        header(top,zh?"自动操作与打法":"Automation & Strategy");
        HFlowContainer Row(){
            var row=new HFlowContainer{MouseFilter=Control.MouseFilterEnum.Ignore};
            row.AddThemeConstantOverride("h_separation",(int)(8*____scale));
            row.AddThemeConstantOverride("v_separation",(int)(5*____scale));
            top.AddChild(row);
            return row;
        }
        Button Option(Control parent,string name,string text,Func<bool> selected,Action select){
            choice(parent,text,selected,select);
            var btn=(Button)parent.GetChild(parent.GetChildCount()-1);
            btn.Name=name;
            ____refreshers.Add(()=>btn.Text=(selected()?"● ":"○ ")+text);
            return btn;
        }
        var mode=Row();
        auto.Reparent(mode,false);
        auto.Name="AdvisorLinkAuto";
        Option(mode,"AdvisorLinkNoSL",zh?"NoSL · 纯顾问":"NoSL · Advisor",
            ()=>!InkEnabled,()=>SetLinkMode(false)).TooltipText=zh?
            "战斗和事件都由 SpireAdvisor 决策。":"Use SpireAdvisor alone for combat and events.";
        Option(mode,"AdvisorLinkSL",zh?"SL · 求解器联动":"SL · Ink Spark",
            ()=>InkEnabled,()=>SetLinkMode(true)).TooltipText=zh?
            "战斗优先用 Ink Spark，先古和问号事件使用内置预测。":
            "Prefer Ink Spark in combat and forecast Ancient and event rewards.";

        var pace=Row();
        label(pace,zh?"Ink 接管节奏":"Ink takeover pace",12,Hud.Cream,true).SizeFlagsVertical=Control.SizeFlags.ShrinkCenter;
        string[] names=zh?new[]{"慢速","正常","快速","极速"}:new[]{"Slow","Normal","Fast","Max"};
        var speeds=new Button[names.Length];
        for(int i=0;i<speeds.Length;i++){
            int index=i;
            speeds[i]=Option(pace,"AdvisorLinkPace"+index,names[index],
                ()=>LinkPace()==index,()=>{if(InkEnabled&&!Coop())SetLinkPace(index);});
        }
        var notice=label(top,zh?"联机开启自动战斗后，SL 和 NoSL 都只操作你的角色。选路、事件、奖励等仅提供建议。":
            "In co-op, SL and NoSL can both automate combat for your character only. Paths, events and rewards stay manual with advice.",12,Hud.Mid,false);
        notice.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        void Lock(Button button,bool disabled){
            button.Disabled=disabled;
            button.AddThemeStyleboxOverride("disabled",button.GetThemeStylebox("normal"));
            button.AddThemeColorOverride("font_disabled_color",new Color(Hud.Muted,0.70f));
            button.MouseDefaultCursorShape=disabled?Control.CursorShape.Arrow:Control.CursorShape.PointingHand;
        }
        ____refreshers.Add(()=>{
            var coop=Coop();
            if(coop)auto.Text=auto.Text.Replace("自动爬塔 (","本人自动战斗 (").Replace("Auto-Play (","Auto-battle for me (");
            notice.Visible=coop;
            pace.Visible=!coop;
            foreach(var speed in speeds)Lock(speed,coop||!InkEnabled);
            lastMouseOptions=(InkEnabled,coop,LinkPace(),AutoOn);
        });
        mousePanel=__instance;
    }
}
