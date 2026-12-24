# CruiserNav

리썰 컴퍼니(Lethal Company)의 **Company Cruiser** 트럭에서 각 행성의 **정문**과 **후문(비상구)** 까지
미리 그려 둔 추천 경로를 바닥에 화살표로 표시해 주는 클라이언트 모드입니다.

- 정문 가는 길: 빨강 / 후문 가는 길: 파랑 / 도착 지점: 초록 원
- 트럭에서 가장 가까운 경로 지점부터 도착지까지만 표시
- 지원 행성: Experimentation, Assurance, Vow, Offense, March, Adamance, Rend, Dine, Titan, Embrion, Artifice
- 다른 플레이어는 모드가 없어도 함께 플레이 가능 (나에게만 보임)

## 설치
1. [BepInExPack](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/) 설치
2. `CruiserNav.dll`과 `routes.txt`를 `BepInEx/plugins/CruiserNav/` 폴더에 넣기

## 설정
첫 실행 후 `BepInEx/config/oi1-50.cruisernav.cfg`

| 항목 | 기본값 | 설명 |
|---|---|---|
| ShowArrows | true | 화살표 켜기/끄기 |
| ToggleKey | N | 게임 중 켜기/끄기 키 (누르면 화면에 ON/OFF와 현재 상태 표시) |
| ShowFireExits | true | 후문 경로 표시 |
| OnlyWhileDriving | true | 운전 중일 때만 표시 |
| RefreshInterval | 0.5 | 갱신 주기(초) |
| ArrowSpacing | 4 | 화살표 간격(m) |

## 빌드
게임이 설치되어 있지 않아도 빌드됩니다. 게임 라이브러리는 NuGet(`LethalCompany.GameLibs.Steam`)에서 받아옵니다.

```bash
dotnet build -c Release
```
결과물: `bin/Release/netstandard2.1/CruiserNav.dll`

### GitHub Actions (자동 빌드)
- `main`에 푸시하면 자동으로 빌드되고, Actions 탭에서 Thunderstore용 zip을 받을 수 있습니다.
- `v1.0.1`처럼 태그를 푸시하면 버전이 `manifest.json`에 자동 반영되고 GitHub Release가 만들어집니다.

```bash
git tag v1.0.0
git push origin v1.0.0
```

## 경로 데이터 (routes.txt)
경로는 행성 지도 이미지 위의 **픽셀 좌표**로 저장됩니다. 각 행성마다 지도 속 우주선(`ship`)과
정문(`main`) 위치를 기준점으로 삼아, 게임 안의 실제 우주선·정문 위치에 맞춰 크기와 회전을 자동으로 맞춥니다.
경로를 고치거나 새 행성을 추가하려면 지도 이미지에서 좌표를 읽어 같은 형식으로 적으면 됩니다.

## 단점
- 지도 이미지 기준으로 변환하므로 수 미터 정도 오차가 있을 수 있습니다.
- 경로 데이터가 없는 행성에서는 아무것도 표시하지 않습니다.

## 라이선스
MIT
