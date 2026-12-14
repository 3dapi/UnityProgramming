using UnityEngine;

// 로컬 Y축 기준으로 오브젝트를 회전시킨다.
// 궤도 피벗에 붙이면 공전, 천체 자체에 붙이면 자전이 된다.
public class PlanetRotator : MonoBehaviour
{
    [Tooltip("초당 회전 각도 (도)")]
    public float degreesPerSecond = 10f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
