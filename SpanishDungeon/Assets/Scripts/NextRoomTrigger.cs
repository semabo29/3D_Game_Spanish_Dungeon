using UnityEngine;

public class NextRoomTrigger : MonoBehaviour
{
    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;

        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (stats == null || stats.IsDead || PlayerStats.GameEnded) return;
        used = true;
        RoomEvents.Clear();

        // En La Vuelta a España la salida termina el nivel
        if (Campaign.Active && LevelRunner.Instance != null)
        {
            LevelRunner.Instance.Complete(stats);
            return;
        }

        // Al salir de las salas 3, 6 y 9 paramos en el chiringuito de Paco
        if (Chiringuito.OpensAfterRoom(stats.currentRoom))
        {
            ModalMenu.OpenShop(stats, stats.currentRoom, () => Advance(player, stats));
        }
        // Al salir de las salas 1, 4 y 7 la abuela te da a elegir una estampita
        else if (Estampitas.OffersAfterRoom(stats.currentRoom))
        {
            ModalMenu.OpenBlessing(stats, () => Advance(player, stats));
        }
        else
        {
            Advance(player, stats);
        }
    }

    private static void Advance(PlayerController player, PlayerStats stats)
    {
        if (player == null || stats == null || stats.IsDead) return;
        if (Estampitas.Has(Estampitas.Id.Hucha))
        {
            for (int i = 0; i < 2; i++) stats.AddCoin();
            GameFeel.FloatingText(player.transform.position + Vector3.up, "HUCHA +2", new Color(1f, 0.65f, 0.75f), 4f);
        }
        stats.AddRoom();
        MapGenerator generator = MapGenerator.Instance != null ? MapGenerator.Instance : FindFirstObjectByType<MapGenerator>();
        if (generator != null) generator.LoadNextRoom(player, stats.currentRoom);
    }
}
