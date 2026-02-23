using UnityEngine;

public class SoundLoader : MonoBehaviour 
{
    //trabajo en progreso, pero muestra cómo cargar sonido desde WAD

    public static AudioClip LoadSound(string soundName)
    {
        foreach (Lump l in WadLoader.lumps)
        {
            if (l.lumpName != soundName)
                continue;

            int p = 0;
            int format = l.data[p++] | ((int)l.data[p++]) << 8;
            if (format != 3)
            {
                Debug.Log("SoundLoader: LoadSound: \"" + soundName + "\" format != 3");
                return null;
            }

            int samplerate = l.data[p++] | ((int)l.data[p++]) << 8;
            int count = (int)(l.data[p++] | (int)l.data[p++] << 8 | (int)l.data[p++] << 16 | (int)l.data[p++] << 24);
            count -= 32; //los paquetes de sonido tienen 16 bytes antes y después de las muestras como relleno

            p += 16; //relleno
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = (float)l.data[p++] / 128f - 1f;

            AudioClip clip = AudioClip.Create(soundName, count, 1, samplerate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        Debug.Log("SoundLoader: LoadSound: Could not find sound \"" + soundName + "\"");
        return null;
    }
}
