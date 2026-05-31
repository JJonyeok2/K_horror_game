using UnityEngine;

namespace KHorrorGame.EditorTools
{
    public static class EstateMeshIntegrityProbe
    {
        public static string FormatIssue(string objectName, Vector3 position, string reason)
        {
            var safeName = string.IsNullOrWhiteSpace(objectName) ? "<unnamed>" : objectName;
            var safeReason = string.IsNullOrWhiteSpace(reason) ? "mesh integrity issue" : reason;
            return string.Format(
                "{0}: {1} at ({2:0.00}, {3:0.00}, {4:0.00})",
                safeReason,
                safeName,
                position.x,
                position.y,
                position.z);
        }
    }
}
