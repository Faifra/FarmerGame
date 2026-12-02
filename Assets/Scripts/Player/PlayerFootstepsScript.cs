using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFootstepsScript : MonoBehaviour
{

    [Header("New Sound System")]
    [SerializeField] private LayerMask floorLayer;

    [SerializeField] private TextureSound[] textureSounds;
    
    //============================================================//
        [System.Serializable]
        private class TextureSound
        {
            public Texture Albedo;
            public AudioClip[] Clips;
        }
    //============================================================//
    
    private Terrain terrain;
    private InputAction moveAction;

    void Start()
    {
        terrain = Terrain.activeTerrain;
        moveAction = InputSystem.actions.FindAction("Move");
        StartCoroutine(CheckGround());
    }

    private IEnumerator CheckGround()
    {
        while (true)
        {
            if(moveAction.ReadValue<Vector2>().magnitude > 0.1f && PlayerCollisionScript.isGrounded()&&
                Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 1.1f, floorLayer))
            {
                
                if(hit.collider.TryGetComponent<Terrain>(out Terrain terrain))
                {
                    yield return StartCoroutine(PlayFootstepSoundFromTerrain(terrain, hit.point));
                }
                else if(hit.collider.TryGetComponent<MeshRenderer>(out MeshRenderer renderer))
                {
                    yield return StartCoroutine(PlayFootstepSoundFromRenderer(renderer));
                }
            }
            yield return null;
        }
    }

    private IEnumerator PlayFootstepSoundFromRenderer(MeshRenderer renderer)
    {
        foreach(TextureSound textureSound in textureSounds)
        {
            if(textureSound.Albedo == renderer.material.GetTexture("_MainTex"))
            {
                AudioClip clip = GetClipFromTextureSound(textureSound);
                AudioManager.instance.PlaySFX(clip, GameManagerScript.GetMaxSFXVolume());
                yield return new WaitForSeconds(clip.length);
                break;
            }
        }
    }

    private AudioClip GetClipFromTextureSound(TextureSound textureSound)
    {
        int clipIndex = Random.Range(0, textureSound.Clips.Length);
        return textureSound.Clips[clipIndex];
    }

    private IEnumerator PlayFootstepSoundFromTerrain(Terrain terrain, Vector3 hitpoint)
    {
        Vector3 terrainPosition = hitpoint - terrain.transform.position;
        Vector3 splatMapPosition = new Vector3(terrainPosition.x / terrain.terrainData.size.x, 0, terrainPosition.z/terrain.terrainData.size.z);
        
        int x = Mathf.FloorToInt(splatMapPosition.x * terrain.terrainData.alphamapWidth);
        int z = Mathf.FloorToInt(splatMapPosition.z * terrain.terrainData.alphamapHeight);

        float [,,] alphaMap = terrain.terrainData.GetAlphamaps(x,z,1,1);

      
        int primaryIndex = 0;
        for(int i = 1; i < alphaMap.Length; i++)
        {
            if(alphaMap[0,0,i] > alphaMap[0, 0, primaryIndex])
            {
                primaryIndex = i;
            }
        }

        foreach(TextureSound textureSound in textureSounds)
        {
            if(textureSound.Albedo == terrain.terrainData.terrainLayers[primaryIndex].diffuseTexture)
            {
                AudioClip clip = GetClipFromTextureSound(textureSound);
                AudioManager.instance.PlaySFX(clip, GameManagerScript.GetMaxSFXVolume());
                yield return new WaitForSeconds(clip.length);
                break;
            }
        }

    }
}
