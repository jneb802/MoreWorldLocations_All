using More_World_Locations_AIO.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace More_World_Locations_AIO.Utils;

public static class WorldUtils
{
    /// <summary>
    /// Returns the nearest loaded location that has a child with the given name.
    /// Other locations can stand close to it, so the first location in range is not always the right one.
    /// </summary>
    public static LocationProxy? GetNearestLocationWithChild(Vector3 center, float distance, string childName)
    {
        LocationProxy? nearest = null;
        float nearestDistance = distance;

        foreach (GameObject obj in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            LocationProxy location = obj.GetComponent<LocationProxy>();
            if (location == null) continue;

            Vector3 position = obj.transform.position;
            float locationDistance = Vector2.Distance(new Vector2(center.x, center.z), new Vector2(position.x, position.z));
            if (locationDistance > nearestDistance) continue;
            if (obj.transform.FindAllRecursive(childName).Count == 0) continue;

            nearest = location;
            nearestDistance = locationDistance;
        }

        return nearest;
    }
}
