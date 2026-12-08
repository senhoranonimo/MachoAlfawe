using Android.Graphics;
using Android.Opengl;
using Android.OS;
using Android.Util;
using Android.Views;
using Java.Nio;
using Javax.Microedition.Khronos.Egl;
using Javax.Microedition.Khronos.Opengles;

namespace MachoAlfawe;

public class Renderer : Java.Lang.Object, GLSurfaceView.IRenderer, SurfaceTexture.IOnFrameAvailableListener
{
    readonly int _w, _h;
    readonly Action<Surface> _onSurface;
    readonly float[] _m = new float[16];
    SurfaceTexture? _st;
    FloatBuffer? _quad;
    int _prog, _tex;
    public GLSurfaceView? View { get; set; }

    public Renderer(int w, int h, Action<Surface> onSurface)
    {
        _w = w; _h = h; _onSurface = onSurface;
    }

    const string Vert = @"
attribute vec2 aPos; attribute vec2 aTex;
uniform mat4 uST;
varying vec2 vTex; varying vec2 vUV;
void main(){ gl_Position=vec4(aPos,0.0,1.0); vUV=aTex; vTex=(uST*vec4(aTex,0.0,1.0)).xy; }";

    // Passo único: nitidez (estilo CAS) + bloom + cor + vinheta + grão
    const string Frag = @"
#extension GL_OES_EGL_image_external : require
precision highp float;
varying vec2 vTex; varying vec2 vUV;
uniform samplerExternalOES uTex;
uniform vec2 uTexel; uniform vec2 uRes; uniform float uTime;
vec3 S(vec2 o){ return texture2D(uTex, vTex + o*uTexel).rgb; }
void main(){
  vec3 c=S(vec2(0.0));
  vec3 nn=S(vec2(0.0,-1.0)), ss=S(vec2(0.0,1.0)), ww=S(vec2(-1.0,0.0)), ee=S(vec2(1.0,0.0));
  vec3 mn=min(c,min(min(nn,ss),min(ww,ee)));
  vec3 mx=max(c,max(max(nn,ss),max(ww,ee)));
  vec3 amp=sqrt(clamp(min(mn,1.0-mx)/max(mx,vec3(0.0001)),0.0,1.0));
  vec3 wt=amp*(-1.0/6.5);
  c=(wt*(nn+ss+ww+ee)+c)/(1.0+4.0*wt);

  vec3 b=vec3(0.0);
  for(int i=0;i<8;i++){
    float a=float(i)*0.785398;
    b+=max(S(vec2(cos(a),sin(a))*7.0)-0.75,0.0);
  }
  c+=b*0.06;

  c=clamp(c,0.0,1.0);
  float l=dot(c,vec3(0.2126,0.7152,0.0722));
  c=mix(vec3(l),c,1.18);
  c=mix(c,c*c*(3.0-2.0*c),0.35);
  c*=vec3(1.03,1.0,0.97);

  vec2 d=vUV-0.5;
  c*=1.0-dot(d,d)*0.45;
  float g=fract(sin(dot(vUV*uRes+uTime,vec2(12.9898,78.233)))*43758.5453);
  c+=(g-0.5)*0.025;
  gl_FragColor=vec4(clamp(c,0.0,1.0),1.0);
}";

    public void OnSurfaceCreated(IGL10? gl, Javax.Microedition.Khronos.Egl.EGLConfig? config)
    {
        var t = new int[1];
        GLES20.GlGenTextures(1, t, 0);
        _tex = t[0];
        GLES20.GlBindTexture(GLES11Ext.GlTextureExternalOes, _tex);
        GLES20.GlTexParameteri(GLES11Ext.GlTextureExternalOes, GLES20.GlTextureMinFilter, GLES20.GlLinear);
        GLES20.GlTexParameteri(GLES11Ext.GlTextureExternalOes, GLES20.GlTextureMagFilter, GLES20.GlLinear);
        GLES20.GlTexParameteri(GLES11Ext.GlTextureExternalOes, GLES20.GlTextureWrapS, GLES20.GlClampToEdge);
        GLES20.GlTexParameteri(GLES11Ext.GlTextureExternalOes, GLES20.GlTextureWrapT, GLES20.GlClampToEdge);

        _st = new SurfaceTexture(_tex);
        _st.SetDefaultBufferSize(_w, _h);
        _st.SetOnFrameAvailableListener(this);

        _prog = GLES20.GlCreateProgram();
        GLES20.GlAttachShader(_prog, Compilar(GLES20.GlVertexShader, Vert));
        GLES20.GlAttachShader(_prog, Compilar(GLES20.GlFragmentShader, Frag));
        GLES20.GlLinkProgram(_prog);

        float[] v = { -1, -1, 0, 0,   1, -1, 1, 0,   -1, 1, 0, 1,   1, 1, 1, 1 };
        _quad = ByteBuffer.AllocateDirect(v.Length * 4)!.Order(ByteOrder.NativeOrder()!)!.AsFloatBuffer()!;
        _quad.Put(v);

        // Cria o VirtualDisplay na thread principal, já com a Surface pronta
        var surface = new Surface(_st);
        new Handler(Looper.MainLooper!).Post(() => _onSurface(surface));
    }

    public void OnSurfaceChanged(IGL10? gl, int width, int height) => GLES20.GlViewport(0, 0, width, height);

    public void OnDrawFrame(IGL10? gl)
    {
        _st!.UpdateTexImage();
        _st.GetTransformMatrix(_m);

        GLES20.GlUseProgram(_prog);
        GLES20.GlActiveTexture(GLES20.GlTexture0);
        GLES20.GlBindTexture(GLES11Ext.GlTextureExternalOes, _tex);
        GLES20.GlUniform1i(GLES20.GlGetUniformLocation(_prog, "uTex"), 0);
        GLES20.GlUniformMatrix4fv(GLES20.GlGetUniformLocation(_prog, "uST"), 1, false, _m, 0);
        GLES20.GlUniform2f(GLES20.GlGetUniformLocation(_prog, "uTexel"), 1f / _w, 1f / _h);
        GLES20.GlUniform2f(GLES20.GlGetUniformLocation(_prog, "uRes"), _w, _h);
        GLES20.GlUniform1f(GLES20.GlGetUniformLocation(_prog, "uTime"), (System.Environment.TickCount % 100000) / 1000f);

        int aPos = GLES20.GlGetAttribLocation(_prog, "aPos");
        int aTex = GLES20.GlGetAttribLocation(_prog, "aTex");
        _quad!.Position(0);
        GLES20.GlVertexAttribPointer(aPos, 2, GLES20.GlFloat, false, 16, _quad);
        GLES20.GlEnableVertexAttribArray(aPos);
        _quad.Position(2);
        GLES20.GlVertexAttribPointer(aTex, 2, GLES20.GlFloat, false, 16, _quad);
        GLES20.GlEnableVertexAttribArray(aTex);

        GLES20.GlDrawArrays(GLES20.GlTriangleStrip, 0, 4);
    }

    public void OnFrameAvailable(SurfaceTexture? st) => View?.RequestRender();

    static int Compilar(int type, string src)
    {
        int s = GLES20.GlCreateShader(type);
        GLES20.GlShaderSource(s, src);
        GLES20.GlCompileShader(s);
        var log = GLES20.GlGetShaderInfoLog(s);
        if (!string.IsNullOrWhiteSpace(log)) Log.Error("macho", log);
        return s;
    }
}
