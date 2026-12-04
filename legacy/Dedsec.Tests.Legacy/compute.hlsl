RWStructuredBuffer<uint> output : register(u0);
[numthreads(64,1,1)] void main(uint3 id:SV_DispatchThreadID)
{
    uint x=id.x+1;
    [loop] for(uint i=0;i<256;i++){x^=x<<13;x^=x>>17;x^=x<<5;}
    output[id.x]=x;
}
