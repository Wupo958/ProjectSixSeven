using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
 
public static class NearbyPlayers
{
    private static readonly List<NetworkObject> s_result = new List<NetworkObject>();
 
    public static List<NetworkObject> Around(Vector3 center, float radius, float height)
    {
        s_result.Clear();
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return s_result;
 
        float radiusSqr = radius * radius;
        foreach (NetworkClient client in network.ConnectedClientsList)
        {
            NetworkObject player = client.PlayerObject;
            if (player == null) continue;
 
            Vector3 offset = player.transform.position - center;
            if (Mathf.Abs(offset.y) > height) continue;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radiusSqr) s_result.Add(player);
        }
        return s_result;
    }
}
 