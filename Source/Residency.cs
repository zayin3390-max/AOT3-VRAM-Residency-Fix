// AOT3 VRAM Residency Fix, v8.0.0. Steam 2916700, Windows x64.
// New bytes and hashes only. The player's own backup provides the restore data.
using System;
using System.Security.Cryptography;
using System.IO;

internal static class Residency {
    internal const int Length = 68943792;
    // 0 = stock, 1 = known FGToggle. IDs 2 and 3 are their corresponding v8 outputs.
    internal static readonly string[] Hashes = {
        "7025ed923ee5561d4102f3bcb33739039347076d05e8f7625da41d4d374fee13",
        "786fa7a8e06695aa53bacbd7c336e0fa9c24962adaa2d62c4b8db0cc4cfc1693",
        "4a2fd3b019f6edc6d0cc3addd41ec6ec124bd49d75d98ffd9e6d92b4533d0d6b",
        "87e2ae115ae1b0f9465999d3485d16e9a34f1882426f7c4e4bc0aa6b6fce792e"
    };
    internal static string Digest(byte[] data) {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }
    internal static int Identify(byte[] b) { return Array.IndexOf(Hashes, Digest(b)); }

    static void Put(byte[] b, int offset, string hex) {
        for (int i = 0; i < hex.Length; i += 2)
            b[offset + i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
    }

    internal static void Apply(byte[] b, int variant) {
        if ((variant != 0 && variant != 1) || b.Length != Length || Identify(b) != variant)
            throw new InvalidDataException("Unsupported input.");

        // v6. Include the new x64 routine and unwind metadata in the existing
        // section padding, using only the known 26917873 executable layout.
        Put(b, 0x22c, "c8681700");  // exception directory size
        Put(b, 0x298, "fedb5503");  // .text VirtualSize
        Put(b, 0x310, "d0681700");  // .pdata VirtualSize
        Put(b, 0xb984b6, "488b4f50e8c15a9c0290");
        // PreferDefault. See Priority.asm for the 256 MiB checks and D3D12 call.
        Put(b, 0x355df80,
            "4883ec38488b10488953184881fa00000010756283780801755c8b502881ca00" +
            "08000081fac0080000740881fa440800007543488b01488d15a37d75004c8d44" +
            "2420ff1085c0782e488b4c2420488b01ba010000004c8bc3c7442428000001a0" +
            "4c8d4c2428ff9070010000488b4c2420488b01ff5010488bc34883c438c3");
        Put(b, 0x40d00bc, "80eb5503feeb5503c8c826040104010004620000");

        // v7. At the initial non-split heap, the preceding movzx has zeroed
        // the upper bits of EAX. Supply priority index 4 to the normal descriptor.
        Put(b, 0xb64dbd, "b00490");

        // v8. Write the zero-padded flag, then set priority to 4 for class 0
        // or 0 for split classes 1-3. Same TLS slot and original heap sizes.
        Put(b, 0xb67aec, "894424544585e40f94c0c1e0028944245865488b042558000000");
        Put(b, 0xb67aec + 44, "40");
        // Precomputed PE checksum for this specific input. Never edit FGToggle.
        Put(b, 0x1e0, variant == 0 ? "03b51c04" : "85811c04");
        if (Identify(b) != variant + 2) throw new InvalidDataException("Output hash mismatch.");
    }
}
