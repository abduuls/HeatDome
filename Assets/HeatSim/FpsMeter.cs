using UnityEngine;

public class FpsMeter : MonoBehaviour
{
    float timer;
    int frames;

    void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime;
        if (timer >= 3f)   // every 3 seconds, print the average
        {
            float fps = frames / timer;
            Debug.Log($"FPS: {fps:F0}   ({1000f / fps:F1} ms per frame)");
            frames = 0;
            timer = 0;
        }
    }
}