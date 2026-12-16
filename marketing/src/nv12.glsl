#version 330 compatibility
uniform vec4 resolution;
uniform sampler2D src;
out vec4 pixel;
float Y(ivec2 p){
    return (16.+219.*dot(texelFetch(src,p,0).rgb,vec3(.2126,.7152,.0722)))/255.;
}
vec2 UV(ivec2 p){
    vec3 rgb=textureLod(src,(vec2(p)+1.)/resolution.zw,0.).rgb;
    return (128.+224.*vec2(dot(rgb,vec3(-.114572,-.385428,.5)),dot(rgb,vec3(.5,-.454153,-.045847))))/255.;
}
void main(){
    ivec2 p=ivec2(gl_FragCoord.xy)*ivec2(4,1);
    if(p.y<int(resolution.w))pixel=vec4(Y(p),Y(p+ivec2(1,0)),Y(p+ivec2(2,0)),Y(p+ivec2(3,0)));
    else {
        p.y=(p.y-int(resolution.w))*2;
        pixel=vec4(UV(p),UV(p+ivec2(2,0)));
    }
}
