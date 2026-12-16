#version 330 compatibility
uniform vec4 resolution;
out vec2 uv;
void main(){
    uv=gl_MultiTexCoord0.xy;
    gl_Position=vec4(gl_Vertex.xy*2.0/resolution.xy-1.,0.,1.-gl_Vertex.z/2150.);
}
