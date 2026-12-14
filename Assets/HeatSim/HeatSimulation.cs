using UnityEngine;

public class HeatSimulation : MonoBehaviour
{
    public ComputeShader heatShader;
    public Renderer bandRenderer;
    public int width = 512;
    public int height = 32;
    [Range(0f, 0.4f)] public float spread = 0.2f;
    public int stepsPerFrame = 10;

    public Vector2 heatPoint = new Vector2(10, 16);
    public float heatRadius = 6f;
    public float heatPower = 0.05f;
    public float cooling = 0.002f;
    public Transform hand;   // the thing that melts the frost (controller or camera)

    RenderTexture sheetA, sheetB;
    int initKernel, stepKernel;

    RenderTexture MakeSheet()
    {
        var t = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf);
        t.enableRandomWrite = true;
        t.wrapModeU = TextureWrapMode.Repeat;
        t.wrapModeV = TextureWrapMode.Clamp;
        t.Create();
        return t;
    }

    void Start()
    {
        sheetA = MakeSheet();
        sheetB = MakeSheet();
        initKernel = heatShader.FindKernel("Init");
        stepKernel = heatShader.FindKernel("Step");
        heatShader.SetInt("Width", width);
        heatShader.SetInt("Height", height);
        heatShader.SetTexture(initKernel, "Result", sheetA);
        Run(initKernel);
    }

    void Update()
    {
        // shoot a laser from the hand: where does it hit the band?
        float power = 0f;
        if (hand != null &&
            Physics.Raycast(hand.position, hand.forward, out RaycastHit hit, 20f) &&
            hit.collider.gameObject == bandRenderer.gameObject)
        {
            heatPoint = new Vector2(hit.textureCoord.x * width,
                                    hit.textureCoord.y * height);
            power = heatPower;   // heater ON
        }

        heatShader.SetFloat("Spread", spread);
        heatShader.SetVector("HeatPoint", heatPoint);
        heatShader.SetFloat("HeatRadius", heatRadius);
        heatShader.SetFloat("HeatPower", power);
        heatShader.SetFloat("Cooling", cooling);

        for (int i = 0; i < stepsPerFrame; i++)
        {
            heatShader.SetTexture(stepKernel, "Source", sheetA);
            heatShader.SetTexture(stepKernel, "Result", sheetB);
            Run(stepKernel);
            (sheetA, sheetB) = (sheetB, sheetA);
        }
        bandRenderer.material.SetTexture("_TempTex", sheetA);
    }

    void Run(int kernel)
    {
        heatShader.Dispatch(kernel, Mathf.CeilToInt(width / 8f), Mathf.CeilToInt(height / 8f), 1);
    }

    void OnDestroy()
    {
        if (sheetA != null) sheetA.Release();
        if (sheetB != null) sheetB.Release();
    }
}