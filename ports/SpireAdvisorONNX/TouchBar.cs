// Copyright (c) 2026 baiye24. MIT.
using Godot;
using System;
namespace SpireAdvisor.Ui;
public sealed class TouchBar:IDisposable {
    readonly CanvasLayer layer=new(){Layer=112};
    readonly HBoxContainer row=new(){Position=new Vector2(18,84)};
    readonly Button _assistBtn,_autoBtn;
    readonly Func<bool> assist;
    readonly Button collapse;
    bool on, folded,dragging;
    public TouchBar(Node root,Action<int> invoke,Func<bool> allow){
        assist=allow;
        root.AddChild(layer);layer.AddChild(row);
        row.AddThemeConstantOverride("separation",5);
        Button Add(string name,Action action){
            var b=new Button{Text=name,CustomMinimumSize=new Vector2(72,54),FocusMode=Control.FocusModeEnum.None};
            b.AddThemeFontSizeOverride("font_size",20);b.Pressed+=action;row.AddChild(b);return b;
        }
        var handle=Add("拖动",()=>{});
        handle.GuiInput+=e=>{
            if(e is InputEventMouseButton b)dragging=b.Pressed;
            if(e is InputEventScreenTouch t)dragging=t.Pressed;
            if(dragging && e is InputEventMouseMotion m)Move(m.Relative);
            if(dragging && e is InputEventScreenDrag d)Move(d.Relative);
        };
        collapse=Add("收起",Fold);
        Add("面板",()=>invoke(8));Add("详情",()=>invoke(7));Add("高亮",()=>invoke(6));
        _assistBtn=Add("辅助",()=>invoke(9));_autoBtn=Add("自动",()=>invoke(10));
        Add("设置",()=>invoke(11));
        row.Resized+=()=>Move(Vector2.Zero);
        row.GetViewport().SizeChanged+=Fit;
        Fit();ApplyTexts();
    }
    void Fit(){row.Scale=Vector2.One*Math.Clamp(row.GetViewportRect().Size.X/980f,0.48f,1.25f);Move(Vector2.Zero);}
    void Move(Vector2 delta){
        var end=row.GetViewportRect().Size-row.Size*row.Scale;
        row.Position=(row.Position+delta).Clamp(Vector2.Zero,new Vector2(Math.Max(0,end.X),Math.Max(0,end.Y)));
    }
    void Fold(){
        folded=!folded;collapse.Text=folded?"展开":"收起";
        for(int i=2;i<row.GetChildCount();i++)row.GetChild<Control>(i).Visible=!folded;
        row.ResetSize();Move(Vector2.Zero);
    }
    public void SetAutoPlayEnabled(bool value){
        if(value!=on||_assistBtn.Disabled==assist()){on=value;ApplyTexts();}
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    void ApplyTexts(){
        _assistBtn.Disabled=!assist();_assistBtn.Text="辅助";
        _autoBtn.Disabled=false;_autoBtn.Text=on?"暂停":"自动";
        _autoBtn.Modulate=on?new Color(0.55f,1f,0.72f):Colors.White;
    }
    public void Dispose(){
        if(GodotObject.IsInstanceValid(layer)){
            if(row.IsInsideTree())row.GetViewport().SizeChanged-=Fit;
            layer.QueueFree();
        }
    }
}
