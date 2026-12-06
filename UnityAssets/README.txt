=== Unity 2017.4.7f1 3D AssetBundle 포장 가이드 ===

1. Unity 2017.4.7f1에서 새 3D 프로젝트를 만듭니다.
2. 이 폴더의 Shaders/ 와 Editor/ 폴더를 통째로 유니티 프로젝트의 Assets/ 폴더 안으로 복사합니다.
   (유니티 상단 메뉴에 'Lobotomy3D -> Build AssetBundles (Win64)'가 생깁니다.)
3. Maya에서 내보낸 3D 문(.fbx)을 Assets/Models/ 에 넣습니다.
4. 새 Material을 만들고 Shader를 'LobotomyUIRemake/ToonOutline'으로 지정한 뒤 3D 문에 입힙니다.
5. 3D 문을 씬에 올리고 Animator(Open/Close 애니메이션)를 연결한 뒤, Assets/Prefabs/MalkuthDoor3D.prefab 으로 저장합니다.
6. Prefab을 선택한 상태에서 Inspector 맨 아래 AssetBundle 이름을 'malkuth_3d'로 지정합니다.
7. 상단 메뉴 [Lobotomy3D -> Build AssetBundles (Win64)]를 클릭하면 Assets/AssetBundles/malkuth_3d 파일이 생성됩니다.
