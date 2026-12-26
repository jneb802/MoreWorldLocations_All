using System.Collections.Generic;
using UnityEngine;

namespace More_World_Locations_AIO;

internal sealed partial class DiceWindow
{
    private bool viewing;
    private float zoom;
    private Camera? rendering;
    private Vector3 position;
    private Quaternion rotation;
    private float fov;
    private readonly List<Renderer> body = new();
    private readonly List<Renderer> hidden = new();

    private void BeginView()
    {
        player.GetComponentsInChildren(true, body);
        if (viewing) return;
        viewing = true;
        Camera.onPreCull += Frame;
        Camera.onPostRender += Restore;
    }

    private void BlendView()
    {
        // Also restore if a render was interrupted before its post-render callback.
        Restore(rendering);
        zoom = Mathf.MoveTowards(zoom, Visible ? 1 : 0, Time.unscaledDeltaTime * 2);
        if (!Visible && zoom == 0) EndView();
    }

    // Let GameCamera and first-person mods compute the normal pose every frame.
    // Override only this render, without changing zoom settings or the player's eye.
    private void Frame(Camera camera)
    {
        GameCamera game = GameCamera.instance;
        if (!game || !npc || !player || rendering || zoom == 0 ||
            (camera != game.m_camera && camera != game.m_skyCamera)) return;
        rendering = camera;
        position = camera.transform.position;
        rotation = camera.transform.rotation;
        fov = camera.fieldOfView;
        float t = Mathf.SmoothStep(0, 1, zoom);
        Transform host = npc.transform;
        Vector3 seat = host.position + host.forward * 3.15f + Vector3.up * .79f;
        Quaternion look = Quaternion.LookRotation(host.position + Vector3.up * .35f - seat);
        if (camera == game.m_camera)
        {
            camera.transform.position = Vector3.Lerp(position, seat, t);
            foreach (Renderer part in body)
            {
                if (!part || part.forceRenderingOff) continue;
                hidden.Add(part);
                part.forceRenderingOff = true;
            }
        }
        camera.transform.rotation = Quaternion.Slerp(rotation, look, t);
        camera.fieldOfView = Mathf.Lerp(fov, 28f, t);
    }

    private void Restore(Camera? camera)
    {
        if (camera != rendering) return;
        foreach (Renderer part in hidden)
            if (part) part.forceRenderingOff = false;
        hidden.Clear();
        if (camera)
        {
            camera!.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
        }
        rendering = null;
    }

    private void EndView()
    {
        Camera.onPreCull -= Frame;
        Camera.onPostRender -= Restore;
        Restore(rendering);
        body.Clear();
        viewing = false;
        zoom = 0;
    }
}
