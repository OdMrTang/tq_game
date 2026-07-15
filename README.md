# 单机台球 Unity 重构版

这个工程使用 Unity 2022.3 LTS，并采用“纯脚本生成 UI + 运行时生成球桌”的方式，按设计稿重建手机台球游戏的主流程和局内对战。

## 当前体验

- 进入大厅后可快速开始 8 球经典对战
- 练习模式与 9 球挑战作为两个轻量入口
- 拖动瞄准、按住蓄力、松开击球
- 力度条、杆法盘、精瞄和左右微调
- 基础进球、犯规、自由球、AI 回合
- 暂停、规则、简化设置和胜负结算
- 练习模式可撤销上一杆

## 打开方式

1. 使用 Unity Hub 打开目录：
   `/Users/apple/Desktop/pro/demo/other/other/unity-solo-billiards`
2. 菜单执行：
   `Solo Billiards > Prepare Project`
3. 点击 Play 直接运行。

## Android 调试包

菜单执行：

`Solo Billiards > Build Android Debug APK`

输出路径：

`Builds/单机台球-Unity-debug.apk`

## Unity Build Automation

工程已提供云端构建入口：

```text
SoloBilliardsCloudBuild.Build
```

在 Unity Dashboard 的 Build Automation 中：

1. 连接包含本工程的 Git 仓库。
2. Unity 版本选择 `2022.3.59f1c1`。
3. 平台选择 Android。
4. 如启用自定义构建方法，填写 `SoloBilliardsCloudBuild.Build`。
5. 环境变量 `UNITY_BUILD_FORMAT` 填 `apk` 或 `aab`。
6. Release AAB 需要在 Build Automation 中配置 Android 签名证书。

默认产物路径：

```text
Builds/单机台球-cloud.apk
Builds/单机台球-cloud.aab
```

也可以通过 `UNITY_BUILD_PATH` 指定产物路径，`UNITY_BUNDLE_VERSION` 和 `UNITY_BUNDLE_VERSION_CODE` 指定版本号。
# tq_game
