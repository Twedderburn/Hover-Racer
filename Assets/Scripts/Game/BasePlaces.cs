using UnityEngine;

namespace HoverRacer
{
    /// The landmarks of Warehouse Nine, in driving order: a submarine in dock, fuel tanks, aircraft shelters, battle tanks, cargo planes and radar domes.
    /// They book their room before anything else outdoors is built. All places are metres after the start line.
    public partial class HallView
    {
        void Places()
        {
            if (!Spot("Submarine", 2290f, -1f, 66f, 66f, 24f) && !Spot("Submarine", 2290f, 1f, 66f, 66f, 24f)) Missing += " Submarine";

            int n = 0;
            for (float s = 3125f; s < 3490f; s += 55f) foreach (float side in new[] { -1f, 1f }) if (Spot("FuelTank", s, side, 68f, 26f, 26f)) n++;
            if (n < 8) Missing += " FuelTank(" + n + ")";

            n = 0;
            for (float s = 4125f; s < 4400f; s += 80f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (!Spot("Shelter", s, side, 76f, 38f, 35f)) continue;
                    n++;
                    Put("Jet", OnGround(last) + lastFront * 15f + Vector3.up * 0.3f, Quaternion.LookRotation(lastFront), Vector3.one * 1.5f, true);
                }
            if (n < 4) Missing += " Shelter(" + n + ")";

            n = 0;
            for (float s = 5005f; s < 5405f; s += 15f)
                foreach (float side in new[] { -1f, 1f })
                    for (int row = 0; row < 2; row++)
                    {
                        // Each tank stands on a block of its own, higher in the second row, so that they show over the barrier
                        if (!Spot("BattleTank", s, side, 49f + 19f * row, 6.5f, 9f, 0f, 2.1f, 0f)) continue;
                        n++;
                        float high = 3.2f + 4.2f * row;
                        lastPut.position += Vector3.up * high;
                        lastPut.rotation *= Quaternion.Euler(0f, side * 32f, 0f);
                        Block(On(last, lastFront), -7.5f, 7.5f, -2f, high, -9f, 9f, "BaseConcrete", "BaseConcrete");
                    }
            if (n < 40) Missing += " BattleTank(" + n + ")";

            n = 0;
            for (float s = 6165f; s < 6420f; s += 88f) foreach (float side in new[] { -1f, 1f }) if (Spot("CargoPlane", s, side, 84f, 41f, 40f, 0f, 1.6f)) n++;
            if (n < 5) Missing += " CargoPlane(" + n + ")";

            n = 0;
            float[] sizes = { 0.85f, 1.2f, 0.95f, 0.7f };
            for (int i = 0; i < 4; i++) if (Spot("BigDome", 8985f + 66f * i, 1f, 72f + (i % 2) * 10f, 26f * sizes[i], 26f * sizes[i], 0f, sizes[i]) || Spot("BigDome", 8985f + 66f * i, -1f, 72f + (i % 2) * 10f, 26f * sizes[i], 26f * sizes[i], 0f, sizes[i])) n++;
            if (n < 3) Missing += " BigDome(" + n + ")";

            // Nothing may stand between the road and a landmark
            float[] free = { 2230f, 2350f, 3090f, 3520f, 4080f, 4450f, 4995f, 5410f, 6110f, 6470f, 8940f, 9230f };
            for (int i = 0; i < free.Length; i += 2)
                for (float s = free[i]; s < free[i + 1]; s += 5f)
                    foreach (float side in new[] { -1f, 1f })
                        for (float x = 38f; x < 76f; x += 5f) { TrackFrame f = track.Sample(s); Claim(f.pos + Flat(f.right) * (side * x), Flat(f.forward), 2.5f, 2.5f, false); }
        }

        Vector3 last, lastFront;
        Transform lastPut;

        /// Books room beside the road and puts a landmark there, as close to x as it fits. halfWide runs along the road, halfDeep away from it.
        bool Spot(string piece, float s, float side, float x, float halfWide, float halfDeep, float turn = 0f, float size = 1f, float give = 40f)
        {
            TrackFrame f = track.Sample(s);
            Vector3 out2 = Flat(f.right) * side, front = Quaternion.Euler(0f, turn, 0f) * -out2;
            for (float far = x; far <= x + give; far += 5f)
            {
                Vector3 p = f.pos + out2 * far;
                if (!Claim(p, Vector3.Cross(Vector3.up, front), halfWide, halfDeep, false, 38f)) continue;
                lastPut = Put(piece, OnGround(p), Quaternion.LookRotation(front), Vector3.one * size, true);
                float r = Mathf.Min(halfWide, halfDeep);
                for (int e = -1; e <= 1; e++) Solid(p + Vector3.Cross(Vector3.up, front) * (e * (halfWide - r)), r);
                last = p; lastFront = front;
                return true;
            }
            return false;
        }
    }
}
