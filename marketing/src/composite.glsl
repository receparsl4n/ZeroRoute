#version 330 compatibility
uniform vec4 resolution,shape,tint,options,region;
uniform sampler2D src;
in vec2 uv;
out vec4 pixel;
const float PI=3.14159265;
float sat(float x){return clamp(x,0.,1.);}
float sq(float x){return x*x;}
float noise(vec2 p){return fract(52.982*fract(dot(p,vec2(.06711056,.00583715))));}
float rounded(vec2 p,vec2 b,float r){
    vec2 d=abs(p)-b+vec2(r);
    return min(max(d.x,d.y),0.)+length(max(d,0.))-r;
}
// A moving bundle of parallel optical paths with travelling caustics.
vec3 ribbon(vec2 p, float t, float k, float strength){
    float s=p.x+t*.045;
    float a=sin(3.0*s+k+t*.24);
    float twist=cos(2.3*s+t*.61+k);
    float center=.27*a+.14*sin(4.5*s-t*.53+k)+.17*s;
    float spread=.038+.255*sqrt(.011+twist*twist);
    float u=(p.y-center)/spread;
    float phase=(u+.028*sin(5.*u+1.6*t+3.*p.x))*18.;
    float width=max(.001,fwidth(phase));
    float order=floor(phase+.5);
    float ratio=.5+.5*cos(phase*2.*PI);
    float bright=pow(ratio,7.)*(1.-smoothstep(.17,.53,width));
    float profile=1.-smoothstep(.94,1.,abs(u));
    float run=fract(.34*s-t*.35+.0019*order+k+.035*sin(1.23*order));
    float streak=pow(max(0.,1.-abs(run-.5)*8.),3.);
    float ridge=exp(-4.*abs(u-.43*sin(3.1*p.x-t*.48)));
    float depth=mix(.24,.94,.5+.5*cos(3.1*s-t*.26+k));
    vec3 hue=mix(vec3(.038,.19,.65),vec3(.18,.6,1.),ridge);
    vec3 m=hue*(.15+.36*ridge+.22*(1.-abs(twist)))+hue*(bright*.97)*(.45+.55*cos(order*.38));
    m+=vec3(.78,.92,1.)*bright*streak*1.25;
    m+=vec3(.11,.43,1.)*.4*exp(-22.*abs(abs(u)-.987));
    return strength*depth*(m*profile+.055*hue*exp(-1.6*u*u));
}
vec3 back(vec2 x){
    float t=resolution.z;
    vec2 p=(x-.5*resolution.xy)/1080.;
    vec2 d=p-options.zw;
    vec3 col=vec3(.022,.029,.044);
    col+=vec3(.055,.085,.155)*exp(-2.4*dot(d,d))*options.y;
    float angle=options.w*.33+.09*sin(t*.31);
    vec2 a=p*mat2(cos(angle),sin(angle),-sin(angle),cos(angle));
    float vertical=resolution.y>resolution.x?1.:0.;
    float y=.38+.13*vertical;
    float light=options.x;
    col+=ribbon(a-vec2(.1,y),t,.3,light);
    col+=ribbon(-a-vec2(.25,y+.075),t*.76,1.9,light*.72);
    col+=vec3(.012,.029,.060)*exp(-7.*sq(p.y+.36*p.x-.26*sin(t*.31)));
    col*=1.-.14*sat(dot(p,p));
    col+=(noise(x*resolution.w)-.5)*.012;
    return col;
}
float logo(vec2 p){
    const vec2 pts[7]=vec2[7](vec2(9,21),vec2(17,11),vec2(54,11),vec2(47,21),vec2(27,41),vec2(13,41),vec2(35,21));
    float d=10000.;
    bool inside=false;
    for(int i=0;i<7;i++){
        vec2 a=pts[i],b=pts[(i+1)%7],ab=b-a,q=p-a;
        vec2 r=q-ab*clamp(dot(q,ab)/dot(ab,ab),0.,1.);
        d=min(d,dot(r,r));
        if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
    }
    return sqrt(d)*(inside?-1.:1.);
}
vec4 mark(vec2 p){
    if(options.x>.5)p=vec2(64)-p;
    float d=logo(p);
    float aa=max(.006,fwidth(d)*.63);
    vec3 base=options.x<.5?mix(vec3(.46,.84,1.),vec3(.068,.41,1.),p.x/59.):
        mix(vec3(.02,.21,.83),vec3(.20,.60,1.),p.x/60.);
    float z=p.x+p.y*.30;
    float shine=exp(-sq((z-options.z)/5.5))*.43+exp(-sq((z-options.z)/18.))*.11;
    float bevel=1.-smoothstep(.0,.44,abs(d));
    vec3 c=base+shine+bevel*vec3(.25,.30,.33);
    if(options.y<.99)c=(base+shine*.4)*options.y;
    float a=1.-smoothstep(-aa,aa,d);
    return vec4(c*a,a);
}
vec4 dial(vec2 d){
    float r=length(d)*2.;
    float a=atan(d.y,d.x)+resolution.z*.10;
    float px=2./shape.z;
    float ring=1.-smoothstep(.0,px*1.6,abs(r-.78));
    float tick=abs(fract(a*90./PI+.5)-.5);
    float stripe=1.-smoothstep(.01,px*30.,tick);
    float h=cos(30.*a)>.95?.026:.012;
    float edge=step(.91-h,r)*step(r,.91)*stripe;
    float glint=pow(max(0.,cos(a-resolution.z*1.8)),18.);
    float x=ring*(.32+.55*glint)+edge*(.5+.4*glint);
    return vec4(tint.rgb*x,x);
}
void main(){
    int kind=int(shape.x+.5);
    vec2 p=(uv-.5)*shape.zw;
    float s=resolution.w;
    if(kind==0)pixel=vec4(back(uv*resolution.xy),1.);
    else if(kind==1)pixel=mark(uv*64.);
    else if(kind==4)pixel=dial(uv-.5);
    else if(kind==5){
        float x=(uv.x+.62*uv.y)/1.62;
        float r=x-(options.x*2.32-.66);
        float v=1.-smoothstep(.54,.541,abs(r));
        vec3 c=mix(vec3(.03,.077,.18),vec3(.018,.21,.87),smoothstep(-.54,.54,r));
        c+=vec3(.13,.42,.76)*smoothstep(.44,.539,r);
        c+=vec3(.12,.38,.88)*step(.535,abs(r));
        pixel=vec4(c*v,v);
    }
    else if(kind==6){
        float d=rounded(p,shape.zw*.5-vec2(110.),38.);
        float a=.64*exp(-max(0.,d)*.028);
        pixel=vec4(0.,0.,.006*a,a);
    }
    else {
        float d=rounded(p,shape.zw*.5,min(options.x,min(shape.z,shape.w)*.5));
        float aa=max(.47/s,.51*fwidth(d));
        float edge=1.-smoothstep(-aa,aa,d);
        vec4 c=vec4(tint.rgb,1.);
        if(kind==2){
            c=texture(src,region.xy+uv*region.zw);
            c.rgb*=tint.rgb;
            c.rgb+=options.z*c.a*exp(-sq((uv.x+.28*uv.y-options.w)*5.));
        }
        if(options.y>0.){
            float line=smoothstep(-aa-options.y,aa-options.y,d);
            c.rgb=mix(c.rgb,vec3(.27,.36,.54),line*.9);
        }
        pixel=c*edge;
    }
    pixel*=shape.y;
}

