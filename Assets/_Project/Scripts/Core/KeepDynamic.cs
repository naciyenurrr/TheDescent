using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Marker: this object and its children move at runtime (a spinning flywheel, a lever).
    /// The scene optimizer must not mark them static, or static batching freezes their meshes in place.
    /// </summary>
    public class KeepDynamic : MonoBehaviour { }
}
