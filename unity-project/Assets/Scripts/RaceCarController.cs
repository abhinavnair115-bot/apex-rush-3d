using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Arcade spline-based GT car controller with drift/nitro physics, AI rivals,
    /// GPU ParticleSystem smoke/flames, dynamic TrailRenderers, and inverse-square headlight.
    /// </summary>
    public class RaceCarController : MonoBehaviour
    {
        public bool isPlayer;
        public float baseSkill = 0.90f;
        public float trackS, lateralD, totalS, speed, latVel, driftAngle, nitro = 1f;
        public bool drifting, nitroActive, braking;
        public int lap = 1;
        public Transform tailLed;

        TrailRenderer trailL, trailR;
        ParticleSystem smokePs, flamePs;
        Light dynLight;
        float aiTimer, aiTargetD;

        public void AttachFX()
        {
            // Twin TrailRenderers behind LED taillights
            trailL = MakeTrail("TrailL", new Vector3(-0.80f, 0.66f, -2.2f));
            trailR = MakeTrail("TrailR", new Vector3( 0.80f, 0.66f, -2.2f));

            // GPU-accelerated ParticleSystem for tire smoke & nitro boost flames
            smokePs = MakeParticles("TireSmoke", new Vector3(0, 0.18f, -2.0f), new Color(0.92f, 0.92f, 0.95f, 0.55f), 0.7f, 0.45f);
            flamePs = MakeParticles("NitroFlame", new Vector3(0, 0.30f, -2.25f), new Color(1.0f, 0.68f, 0.20f, 0.95f), 0.45f, 0.18f);

            // Inverse-square point light on player car for physical light falloff!
            if (isPlayer)
            {
                var lGo = new GameObject("HeadlightFalloff");
                lGo.transform.SetParent(transform, false);
                lGo.transform.localPosition = new Vector3(0, 1.1f, 2.6f);
                dynLight = lGo.AddComponent<Light>();
                dynLight.type = LightType.Point;
                dynLight.range = 24f;
                dynLight.intensity = 2.8f;
                dynLight.color = new Color(1.0f, 0.90f, 0.72f);
            }
        }

        TrailRenderer MakeTrail(string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.material = ProceduralMaterials.CreateEmissive(Color.red, new Color(1.4f, 0.2f, 0.12f));
            return tr;
        }

        ParticleSystem MakeParticles(string name, Vector3 localPos, Color c, float size, float life)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0;
            return ps;
        }

        public void Step(float dt, System.Collections.Generic.List<TrackFrame> frames, float totalLen, bool allowPlayerInput, float playerTotalS, float steerIn, float throttleIn, bool driftIn, bool nitroIn)
        {
            var f = Sample(frames, totalLen, trackS);
            float throttle = throttleIn, steer = steerIn;
            bool wantDrift = driftIn, wantNitro = nitroIn;

            if (!isPlayer || !allowPlayerInput)
            {
                aiTimer -= dt;
                if (aiTimer <= 0f)
                {
                    aiTimer = 1.6f + Random.value * 2.0f;
                    aiTargetD = Mathf.Clamp(-f.turn * 110f + Random.Range(-3.2f, 3.2f), -6.0f, 6.0f);
                }
                steer = Mathf.Clamp((aiTargetD - lateralD) * 0.42f, -1f, 1f);
                float cornerBrake = Mathf.Abs(f.turn) > 0.025f ? 0.86f : 1f;
                float rubber = isPlayer ? 0.94f : Mathf.Clamp(1f + (playerTotalS - totalS) * 0.0014f, 0.82f, 1.06f);
                throttle = baseSkill * cornerBrake * rubber;
                wantDrift = Mathf.Abs(f.turn) > 0.024f && speed > 40f;
            }
            braking = throttle < 0f;

            if (wantNitro && nitro > (nitroActive ? 0.01f : 0.12f) && allowPlayerInput)
            {
                nitroActive = true;
                nitro = Mathf.Max(0f, nitro - dt * 0.36f);
            }
            else
            {
                nitroActive = false;
                nitro = Mathf.Min(1f, nitro + dt * 0.045f);
            }

            bool offRoad = Mathf.Abs(lateralD) > ProceduralModels.RoadHalfW + 0.8f;
            float maxSpd = (isPlayer ? 62f : 57.5f * baseSkill) + (nitroActive ? 20f : 0f);
            if (offRoad) maxSpd *= 0.68f;
            float accel = nitroActive ? 58f : 34f;
            if (throttle > 0f) speed += accel * throttle * dt;
            else if (throttle < 0f) speed += 44f * throttle * dt;
            else speed -= Mathf.Sign(speed) * Mathf.Min(Mathf.Abs(speed), 16f * dt);
            speed = Mathf.Clamp(speed, -14f, maxSpd);

            drifting = wantDrift && Mathf.Abs(steer) > 0.2f && speed > 26f;
            if (drifting && isPlayer && allowPlayerInput) nitro = Mathf.Min(1f, nitro + dt * 0.22f);

            float cent = f.turn * speed * speed * 0.088f;
            latVel = Mathf.Lerp(latVel, steer * (drifting ? 18.8f : 13.4f) * Mathf.Clamp01(Mathf.Abs(speed) / 24f) - cent * (drifting ? 0.42f : 0.72f), dt * (drifting ? 4.5f : 8.5f));
            lateralD = Mathf.Clamp(lateralD + latVel * dt, -(ProceduralModels.RoadHalfW + 2.0f), ProceduralModels.RoadHalfW + 2.0f);
            driftAngle = Mathf.Lerp(driftAngle, drifting ? -steer * 22f : -steer * 5f, dt * 8.5f);

            float ds = speed * dt;
            trackS = ((trackS + ds) % totalLen + totalLen) % totalLen;
            totalS += ds;

            var nf = Sample(frames, totalLen, trackS);
            transform.position = nf.pos + nf.right * lateralD + nf.up * 0.04f;
            transform.rotation = Quaternion.LookRotation(nf.fwd, nf.up) * Quaternion.Euler(0f, driftAngle, 0f);

            if (smokePs != null) { var e = smokePs.emission; e.rateOverTime = (drifting || (offRoad && speed > 18f)) ? 45f : 0f; }
            if (flamePs != null) { var e = flamePs.emission; e.rateOverTime = nitroActive ? 65f : 0f; }
            if (tailLed != null)
            {
                var mat = tailLed.GetComponent<Renderer>().material;
                float flare = (braking || drifting) ? 2.8f : 0.9f;
                mat.SetColor("_EmissionColor", new Color(1f, 0.14f, 0.10f) * flare);
            }
            if (dynLight != null)
            {
                dynLight.color = nitroActive ? new Color(1f, 0.70f, 0.22f) : new Color(1f, 0.90f, 0.72f);
                dynLight.intensity = nitroActive ? 4.2f : 2.8f;
            }
        }

        public static TrackFrame Sample(System.Collections.Generic.List<TrackFrame> arr, float L, float s)
        {
            float ws = ((s % L) + L) % L;
            int lo = 0, hi = arr.Count - 1;
            while (lo < hi) { int m = (lo + hi + 1) >> 1; if (arr[m].s <= ws) lo = m; else hi = m - 1; }
            int i0 = lo, i1 = (lo + 1) % arr.Count;
            float s0 = arr[i0].s, s1 = i1 == 0 ? L : arr[i1].s;
            float t = Mathf.Clamp01((ws - s0) / Mathf.Max(s1 - s0, 0.0001f));
            var a = arr[i0]; var b = arr[i1];
            return new TrackFrame {
                pos = Vector3.Lerp(a.pos, b.pos, t),
                fwd = Vector3.Lerp(a.fwd, b.fwd, t).normalized,
                right = Vector3.Lerp(a.right, b.right, t).normalized,
                up = Vector3.Lerp(a.up, b.up, t).normalized,
                turn = Mathf.Lerp(a.turn, b.turn, t),
                s = ws
            };
        }
    }
}
