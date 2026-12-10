using Dollcov.Core.Health;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>총알이 맞는 부위 충돌체.</summary>
    public class Hitbox : MonoBehaviour
    {
        public Actor Owner;
        public BodyPartType Part;
    }
}
