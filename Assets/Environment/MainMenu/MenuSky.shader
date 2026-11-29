Shader "HoneyPaws/Menu Sky"
{
    Properties
    {
        _Zenith ("Цвет неба сверху", Color) = (.25,.43,.7,1)
        _Horizon ("Цвет горизонта", Color) = (.7,.8,.83,1)
        _Ground ("Цвет под горизонтом", Color) = (.3,.35,.24,1)
        _SunColor ("Солнце", Color) = (1,.9,.65,1)
        _Daylight ("Дневной свет", Range(0,1)) = 1
        _SunDirection ("Направление солнца", Vector) = (0,.8,1,0)
        _MoonDirection ("Направление луны", Vector) = (-.8,.4,.3,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 vertex:SV_POSITION; float3 direction:TEXCOORD0; };
            float4 _Zenith, _Horizon, _Ground, _SunColor, _SunDirection, _MoonDirection;
            float _Daylight;
            v2f vert(float4 vertex:POSITION)
            {
                v2f output; output.vertex=UnityObjectToClipPos(vertex); output.direction=vertex.xyz; return output;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            float cloudNoise(float2 p)
            {
                return noise(p)*.57+noise(p*2.1)*.28+noise(p*4.3)*.15;
            }
            float4 frag(v2f input):SV_Target
            {
                float3 direction=normalize(input.direction);
                float3 color=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(0,.8,max(0,direction.y)));
                color=lerp(color,_Ground.rgb,smoothstep(0,.14,-direction.y));
                // Облака движутся медленно и остаются мягкими над низким горизонтом.
                float2 cloudsUV=direction.xz/max(.16,direction.y+.25)*1.6+float2(_Time.y*.009,_Time.y*.003);
                float cloud=smoothstep(.51,.73,cloudNoise(cloudsUV))*smoothstep(.02,.2,direction.y);
                float3 cloudColor=lerp(float3(.13,.16,.23),lerp(_Horizon.rgb,float3(1,.98,.93),.7),_Daylight);
                color=lerp(color,cloudColor,cloud*.62);
                float sunDot=saturate(dot(direction,normalize(_SunDirection.xyz)));
                float sunDisk=smoothstep(.99992,.99996,sunDot);
                float halo=pow(sunDot,600)*.3+pow(sunDot,24)*.04;
                color+=_SunColor.rgb*(sunDisk*2+halo)*_Daylight;
                float night=1-_Daylight;
                float moonDot=saturate(dot(direction,normalize(_MoonDirection.xyz)));
                float moon=smoothstep(.99980,.99988,moonDot);
                color+=float3(.66,.75,.91)*(moon*.85+pow(moonDot,700)*.08)*night;
                // Неподвижное звёздное поле плавно появляется вместе с ночью.
                float2 uv=float2(atan2(direction.x,direction.z)/6.2831853+.5,asin(direction.y)/3.14159265+.5);
                float2 grid=uv*float2(1000,500), cell=floor(grid);
                float seed=hash(cell);
                float2 centre=float2(hash(cell+13.7),hash(cell+51.3))*.6+.2;
                float radius=length(frac(grid)-centre);
                float stars=(1-smoothstep(.025,.13,radius))*step(.9975,seed);
                color+=stars*float3(.75,.83,1)*night*smoothstep(.02,.25,direction.y)*(1-cloud);
                return float4(color,1);
            }
            ENDCG
        }
    }
}
