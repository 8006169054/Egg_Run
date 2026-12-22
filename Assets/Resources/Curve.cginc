// The world is laid out straight along z; only the picture bends, around the place the camera follows. Same sums as Art.CurveX.
float4 _Curve, _Curve2; // width, waves per metre, start
float4 _CurveAt;        // z that stays in place, CurveX there, slope there
float CurveX(float z) {
  float r = saturate(z / 80); r *= r * (3 - 2 * r); // the base is straight
  return r * (_Curve.x * sin(z * _Curve.y + _Curve.z) + _Curve2.x * sin(z * _Curve2.y + _Curve2.z));
}
float3 Bent(float3 w) {
  float d = clamp(w.z - _CurveAt.x, -110, 110);
  w.x += CurveX(_CurveAt.x + d) - _CurveAt.y - _CurveAt.z * d;
  return w;
}
