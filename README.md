# 单词记忆器 v1

桌面半透明悬浮面板：添加英语单词竖向滚动展示，支持搜索，UI 与「文件检索器」一致。

## 直接使用（无需安装任何东西）

**方式一：下载 Release（推荐，普通用户）**

前往 [Releases 页面](https://github.com/wyh-hyw/WordMemorizer/releases/latest) 下载 `WordMemorizer-v1.0.0-win64.zip`，解压后双击 `单词记忆器.exe` 即可运行。

**方式二：克隆仓库（想看/改源码）**

```bash
git clone https://github.com/wyh-hyw/WordMemorizer.git
```

然后双击运行：

```
publish\单词记忆器.exe
```

这是 **self-contained 免依赖版**，任何 Win10/11 电脑双击即跑，无需安装 .NET。

> 整个 `publish` 文件夹（或 Release zip 解压出的文件夹）拷走即可在别的电脑上用（便携）。

## 功能

| 操作 | 方式 |
|---|---|
| 添加单词 | 点右上角「＋ 添加」→ 弹窗输入（每行一个单词，可一次添加多个） |
| 搜索 | 顶部搜索框输入关键字（模糊匹配，多关键字用空格分隔） |
| 复制单词 | 单击单词，或右键 → 复制 |
| 移除单词 | 右键 → 移除 |
| 移动窗口 | 按住顶部标题栏拖动 |
| 调整大小 | 拖右下角「◢」手柄 |
| 调整透明度 | 底部「透明度」滑条（30%–100%，自动保存） |
| 自动滚动 | 单词竖向单列排列，**超出窗口高度时自动循环滚动**；鼠标悬停暂停，放得下则静止 |
| 退出 | 右上角「✕」 |

## 数据存储

- 单词列表 + 窗口位置/大小/透明度 → `publish\config.json`（自动保存）
- 程序异常 → `publish\error.log`（不弹窗）

## 项目结构

```
单词记忆器\
├─ 单词记忆器.csproj        WPF 工程定义 (net8.0-windows)
├─ app.ico                  应用图标
├─ App.xaml / App.xaml.cs   入口：单实例守卫 + 异常日志
├─ MainWindow.xaml(.cs)     透明主窗：拖动/缩放/搜索/滚动
├─ InputDialog.xaml(.cs)    添加单词输入弹窗
├─ Models\WordItem.cs       单词条目模型
├─ Services\ConfigService.cs JSON 配置持久化
├─ tools\generate-icon.ps1  图标生成脚本
└─ publish\                 免依赖可执行版（直接运行这里）
```
