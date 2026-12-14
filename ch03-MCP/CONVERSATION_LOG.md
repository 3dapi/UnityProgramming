# ch03-MCP 작업 기록

Unity MCP(MCP for Unity)로 Claude Code가 Unity 에디터를 직접 조작한 작업 기록.

- 프로젝트: `ch03-MCP` (Unity 6000.0.85f2)
- 씬: `Assets/Scenes/Mcp.unity`
- 작성일: 2026-12-15

---

## 1. 씬 루트 오브젝트 조회

**요청:** 현재 열려 있는 Unity 씬의 루트 오브젝트 목록을 알려줘.

**결과:** `manage_scene(get_hierarchy)`로 조회. Mcp 씬의 루트 오브젝트는 6개.

| # | 이름 | 태그 | 주요 컴포넌트 | 자식 |
|---|------|------|---------------|------|
| 1 | Main Camera | MainCamera | Camera, AudioListener | 0 |
| 2 | Floor | Untagged | MeshFilter, MeshCollider, MeshRenderer | 0 |
| 3 | DirLight_Red | Untagged | Light | 0 |
| 4 | DirLight_Green | Untagged | Light | 0 |
| 5 | DirLight_Blue | Untagged | Light | 0 |
| 6 | Cubes | Untagged | Transform (그룹) | 5 |

---

## 2. 사용하지 않는 패키지 제거

**요청:** 사용하지 않는 패키지 전부 uninstall

**판단 근거:** 프로젝트에 C# 스크립트가 없고, 3D 씬 하나와 머티리얼만 있음. `packages-lock.json`의 의존성과 `ProjectSettings`(Input System 전용 설정 `activeInputHandler: 1`)를 확인해서 제거 대상을 정함.

**제거한 일반 패키지 (7개):** 2D Sprite, 2D Tilemap, Version Control(collab-proxy), JetBrains Rider Editor, Multiplayer Center, Timeline, Visual Scripting

**제거한 내장 모듈 (18개):** AI, AndroidJNI, AssetBundle, Cloth, Director, Terrain Physics, Tilemap, Umbra, Unity Analytics, UnityWebRequest(AssetBundle/Audio/Texture/WWW), Vehicles, Video, VR, Wind, XR

**두 번째 요청에서 추가로 제거:** Accessibility 모듈

**남긴 패키지 (19개)와 이유:**

| 패키지 | 이유 |
|---|---|
| unity-mcp | 지금 사용 중인 MCP 도구 |
| URP, uGUI, Terrain, Physics | URP가 의존 |
| Input System | 새 Input System 전용으로 설정되어 있음 |
| Visual Studio Editor, Test Framework | 사용 중인 IDE, unity-mcp가 의존 |
| Animation, Physics2D, ScreenCapture, ImageConversion, UIElements, UnityWebRequest | unity-mcp가 의존 |
| Audio | 카메라에 AudioListener가 있음 |
| Particle System | URP 파티클 셰이더 에디터 코드가 사용 |
| IMGUI, UI, JSONSerialize | 다른 패키지가 의존 |

**검증:**
- 제거 직후 PlasticSCM/Rider 잔여 DLL 때문에 TypeLoadException이 났지만 재컴파일 후 사라짐.
- `UniversalRenderPipelineGlobalSettings`의 "Missing types" 경고는 패키지 제거 이전부터 있던 것.
- 되돌리기: `git checkout -- Packages/manifest.json`

---

## 3. 태양계 모델 구현

**요청:** 라이팅과 Floor는 그대로 두고 태양, 수성, 금성, 지구, 달 모델을 구현. 태양은 지구의 3배, 수성은 0.5배, 금성은 같은 크기, 달은 지구의 절반.

**구현 (지구 스케일 = 1 기준):**

| 천체 | 크기 | 공전 반지름 |
|---|---|---|
| Sun | 3 | 중심 |
| Mercury | 0.5 | 4 |
| Venus | 1 | 6.5 |
| Earth | 1 | 10 |
| Moon | 0.5 | 지구에서 1.5 |

**계층 구조:**

```
SolarSystem (0, 1.5, 0)
├─ Sun
├─ MercuryOrbit ─ Mercury
├─ VenusOrbit ─ Venus
└─ EarthOrbit
   └─ EarthSystem
      ├─ Earth
      └─ MoonOrbit ─ Moon
```

- 각 `*Orbit` 피벗을 Y축으로 돌리면 공전하고, 천체 자체를 돌리면 자전한다.
- 달은 `EarthSystem` 아래에 있어서 지구를 따라 태양을 돈다.
- `Cubes` 그룹은 삭제. 카메라는 전체가 보이도록 (0, 16, -22)로 옮김.
- 추가된 파일: `Assets/Scripts/Rotator.cs`, `Assets/Materials/M_Sun|M_Mercury|M_Venus|M_Earth|M_Moon.mat`

**문제와 해결:** 처음에 URP Lit 셰이더로 머티리얼을 만들었더니 마젠타색으로 나옴. 확인해 보니 이 프로젝트는 URP 패키지가 설치되어 있지만 실제로는 **Built-in 렌더 파이프라인**으로 렌더링하고 있었음(Floor도 Standard 셰이더 사용). 그래서 머티리얼을 전부 **Standard** 셰이더로 바꿈.

---

## 4. 달 공전 속도와 머티리얼 색

**요청:** 달의 공전 속도 올리고, 수성은 회색, 금성은 금색, 태양은 주황색.

- `MoonOrbit` 속도: 50 → **150** 도/초
- `M_Mercury`: 회색 (0.5, 0.5, 0.5), 매트
- `M_Venus`: 금색 (1, 0.766, 0.336), metallic 0.3, smoothness 0.55, 약한 발광
  - metallic 0.9로 했을 때는 어두운 배경과 빨간 조명을 반사해서 암적색으로 보여서 낮춤.
- `M_Sun`: 주황색 (1, 0.4, 0), 발광 (1, 0.35, 0) × 1.2

---

## 5. 조명을 흰색 하나로 변경

**요청:** 조명을 흰색 하나로 바꿔줘.

- `DirLight_Green`, `DirLight_Blue` 삭제
- `DirLight_Red` → **`DirLight_White`**: 흰색, 강도 1.1, 회전 (50, -30, 0), 부드러운 그림자
- 태양의 그림자 생성(Cast Shadows)을 끔
- 같은 요청이 한 번 더 왔을 때 확인해 보니 이미 흰색 조명 하나만 있어서 변경 없음

---

## 6. 스크립트 이름 변경: Rotator → PlanetRotator

**요청:** PlanetRotator로 변경함. 클래스 내부도 변경.

- 파일은 이미 `PlanetRotator.cs`로 바뀌어 있었고, 클래스 이름만 `Rotator` → `PlanetRotator`로 수정.
- `.meta`의 GUID가 그대로라서 씬에 붙어 있던 컴포넌트 9개가 모두 유지됨 (Missing Script 0개).

**최종 스크립트 (`Assets/Scripts/PlanetRotator.cs`):**

```csharp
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
```

**`degreesPerSecond` 값:**

| 오브젝트 | 값 |
|---|---|
| Sun | 5 |
| MercuryOrbit / Mercury | 40 / 10 |
| VenusOrbit / Venus | 16 / -4 |
| EarthOrbit / Earth | 10 / 60 |
| MoonOrbit / Moon | 150 / 50 |

---

## 참고

- 이 프로젝트는 URP 패키지가 있지만 **Built-in 파이프라인**으로 렌더링된다. 새 머티리얼은 Standard 셰이더를 써야 한다.
- 씬 변경을 되돌리려면 `git checkout -- Assets/Scenes/Mcp.unity` (Cubes와 RGB 조명이 돌아오고 태양계 작업은 사라짐).
