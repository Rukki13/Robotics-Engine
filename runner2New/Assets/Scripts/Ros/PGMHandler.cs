using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class PGMHandler
{

    /// <summary>
    /// Reads a PGM (P5) file into a Texture2D (8-bit grayscale).
    /// Flips vertically so that the top of the PGM is at the top of the Texture.
    /// </summary>
    public static Texture2D ReadPGM(string filePath) {
        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        using (var br = new BinaryReader(fs)) {
            // 1) Read magic number ("P5")
            string magic = ReadNextToken(br);
            if (magic != "P5")
                throw new Exception("Not a valid P5 PGM file.");

            // 2) Read width, height
            int width = int.Parse(ReadNextToken(br));
            int height = int.Parse(ReadNextToken(br));

            // 3) Read max grayscale value
            int maxVal = int.Parse(ReadNextToken(br));
            if (maxVal != 255)
                throw new Exception("Only 8-bit PGM (maxVal=255) is supported.");

            // 4) Read pixel data (width * height bytes)
            byte[] pixelData = br.ReadBytes(width * height);
            if (pixelData.Length < width * height)
                throw new Exception("PGM file ended prematurely.");

            // 5) Create the Texture2D (8-bit single-channel = R8 in Unity)
            Texture2D texture = new Texture2D(width, height, TextureFormat.R8, false);

            // 6) Convert the raw bytes into Color32, flipping vertically for Unity
            Color32[] colors = new Color32[width * height];
            for (int y = 0; y < height; y++) {
                int srcRowStart = y * width;
                int destRowStart = (height - 1 - y) * width;  // flip vertically

                for (int x = 0; x < width; x++) {
                    byte g = pixelData[srcRowStart + x];
                    colors[destRowStart + x] = new Color32(g, g, g, 255);
                }
            }

            texture.SetPixels32(colors);
            texture.Apply();

            return texture;
        }
    }

    /// <summary>
    /// Helper method to read the next "token" from a BinaryReader, skipping comments (#) and whitespace.
    /// </summary>
    private static string ReadNextToken(BinaryReader br) {
        // Skip leading whitespace
        int c;
        do {
            c = br.Read();
            if (c == -1) throw new EndOfStreamException("Unexpected end of file while reading token.");
        } while (char.IsWhiteSpace((char)c));

        // If we encounter a comment (#), skip to end of line
        if ((char)c == '#') {
            // Skip the entire comment line
            while (true) {
                c = br.Read();
                if (c == -1 || c == '\n' || c == '\r')
                    break;
            }
            // Read the next token after the comment
            return ReadNextToken(br);
        }

        // Read actual token characters until next whitespace or comment
        StringBuilder sb = new StringBuilder();
        sb.Append((char)c);

        while (true) {
            // Peek next char (don’t advance the stream yet)
            if (br.PeekChar() == -1) break;
            char nextChar = (char)br.PeekChar();

            if (char.IsWhiteSpace(nextChar) || nextChar == '#')
                break;

            sb.Append(nextChar);
            br.Read(); // consume
        }

        return sb.ToString();
    }



    public static void WritePGM(Texture2D texture, string filePath) {
        if (texture.format != TextureFormat.R8)
            throw new Exception("Texture must be R8 format to export as 8-bit PGM.");

        int width = texture.width;
        int height = texture.height;
        Color32[] pixels = texture.GetPixels32();

        // Extract grayscale bytes
        byte[] grayBytes = new byte[width * height];
        for (int y = 0; y < height; y++) {
            // Because Unity’s bottom row is index 0, we flip again
            int srcRowStart = (height - 1 - y) * width;
            int destRowStart = y * width;

            for (int x = 0; x < width; x++) {
                grayBytes[destRowStart + x] = pixels[srcRowStart + x].r;
            }
        }

        // Write P5 header + data
        using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs)) {
            // ASCII header
            string header = $"P5\n{width} {height}\n255\n";
            bw.Write(System.Text.Encoding.ASCII.GetBytes(header));

            // Binary data
            bw.Write(grayBytes);
        }

        Debug.Log("PGM saved to: " + filePath);
    }
}
