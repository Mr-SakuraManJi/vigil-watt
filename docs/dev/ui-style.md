# 界面视觉规则

> 改界面、加颜色、加图标之前先读本文。色值的唯一来源是 `src/VigilWatt.App/Services/UiPalette.cs`，
> 字号与卡片样式在 `App.xaml` 的资源字典里；本文只写**规则和为什么**，值变了以代码为准。

## 1. 总原则：颜色只表达电量状态

四档状态色（绿 / 琥珀 / 红 / 蓝）是**全局同一把尺子**，各界面共用同一组色值，不做按设备、按品牌、按用户偏好的自定义颜色。

原因：低电量气泡只在跨阈值时弹一次，**红色是之后唯一的持续提示**。允许改色等于允许静默关掉告警。

由此派生出两条推论：

- **设备身份不靠颜色区分**，靠图标形状（见 §5）。
- **来源（蓝牙 / 2.4G / 有线 / 本机）用独立色相**，且刻意避开状态色的红绿琥珀，免得"这是来源还是电量"分不清（见 §3）。

## 2. 电量状态色

| 语义 | 色值 | 取值条件 |
|---|---|---|
| 充电中 | `#0A84FF` | `charging == true`，优先于电量档位 |
| 低电量 | `#E2445C` | `percent <= 20` |
| 中电量 | `#FAAA17` | `percent <= 50` |
| 良好 | `#34C759` | `percent > 50` |
| 离线 / 无读数 | `#8E8E93` | `percent == null`，或 `IsOnline == false` |

- 阈值的单一来源是 `UiPalette.BatteryLevel()`；不要在页面里另写一份 `if (p < 20)`。
- 多系列图表循环取色用 `UiPalette.SeriesColors`（首位是充电蓝，作为主系列色）。

## 3. 来源徽标色

| 来源 | 色值 | 说明 |
|---|---|---|
| 蓝牙 | `#0A84FF` | 蓝牙的通用色 |
| 2.4G | `#AF52DE` | 紫，与蓝牙蓝拉开 |
| 有线 | `#5E7C99` | 钢蓝灰，比蓝牙更暗更灰，不抢色相 |
| 本机 | `#30B0C7` | 青 |
| 未知 | `#8E8E93` | **与离线共用同一个灰**，表示"没有信息"而不是"某种链路" |

徽标是**胶囊底 + 同色文字**：底色取同色 16% 不透明度（`UiPalette.Tint()` 默认 `alpha = 0x28`），明暗主题下都够淡，不抢电量条。

徽标本身写着「有线」「2.4G」等文字，**颜色只做辅助**，不是唯一信息载体。

蓝牙徽标左侧加系统蓝牙符文（Segoe `E702`），有线徽标左侧加自绘线缆插头（`WiredCableIconFactory`），颜色跟徽标文字走。2.4G 仍只显示文字。系统 USB 符文看起来像接口，线缆构图才像「插着线」。不搬厂商素材。

## 4. 指标标签色（DPI / 档位 / 回报率）

| 指标 | 色值 |
|---|---|
| DPI | `#1D9E75` |
| 档位 | `#BA7517` |
| 回报率 | `#534AB7` |

- **只给标签上色，数值保持主题前景色**。颜色当路标用，不让彩色数字跟右侧大号百分比抢注意力。
- 三个色相刻意避开来源徽标（蓝/紫/青）与状态色（红/琥珀/绿/蓝/灰），取更深的中间调。
- 未获取的项用灰（`Offline`），不上色。

## 5. 图标：形状承载身份，颜色承载电量

- **设备类型图标**按 `DeviceKind` 现画，名义框统一 `14×13` 再整体缩放到 22px，各类型视觉大小才一致（`DeviceIconFactory.Scaled`）。
- **图标颜色跟随电量状态色**（`IconColor = PrimaryColor`），不是中性色——所以"形状 = 这台是什么，颜色 = 它还有多少电"。
- **接收器体系标签**（Bolt / Unifying 等）用 `14px` 小尺寸，跟在链路徽标之后；目录没登记就整块不占位。
- **详情页 Hero 可以用厂商产品图**：图只表达“这是什么设备”，不参与电量状态取色；没有图或解码失败时回退同一套几何图标。图片放在中性卡片底上，不按品牌加底色；悬停时右下角出现调整按钮，只改配色，不另开设置页（格式见 [../project/device-images.md](../project/device-images.md)）。
- `bolt` / `unifying` 直接复用 **OpenLogi** 的官方 path 原文（MIT, Copyright (c) 2026 AprilNEA），不是手绘近似；其余体系（Nano / LIGHTSPEED / 27MHz）为自绘几何。**范围仅限设备列表的小尺寸体系标签**，不用于应用图标、安装包或宣传物料。
- 画好的图标元素**不能存进行模型**：行复用会把同一个元素交给第二个容器（`runtime-pitfalls.md` §22）。每个行容器各持一个 presenter 实例。

## 6. 字体与字号

字体**钉死 `Segoe UI`**（`ContentControlThemeFontFamily` / `TextControlThemeFontFamily`）。Win10 没有 `Segoe UI Variable`，用系统默认字体在 Win10 上会宽 5~8%，排版走样（`runtime-pitfalls.md` §13）。

| 用途 | 样式 | 字号 / 字重 |
|---|---|---|
| 页面标题 | `AppPageTitleStyle` | 18 / SemiBold |
| 页面副标题 | `AppPageSubtitleStyle` | 12 / 次要前景色，超出省略 |
| 卡片标签 | `AppCardLabelStyle` | 12 / 次要前景色 |
| 卡片脚注 | `AppCardFootnoteStyle` | 11 / 三级前景色，超出省略 |
| 设备名 | 页面内联 | 15 / SemiBold |
| 来源徽标 / 体系标签 | 页面内联 | 10 / SemiBold |

新增字号前先问：现有的六档够不够？多一档字号就多一套对齐要维护。

## 7. 卡片与间距

- 通用卡片 `AppCardStyle`：圆角 14、`AppGlassFillBrush` 半透玻璃底、`AppGlassStrokeBrush` 亮描边 1px（两个资源在 `App.xaml` 的 `ThemeDictionaries` 里分明暗两套）。**各页共用，不要各自重复写这几条属性**。
- 指标卡 `AppKpiCardStyle`：继承通用卡片，`Padding = 14,10`。四张并排时留白要收着。
- 设备行内：图标与内容列间距 14，内容列内元素间距 6，同行徽标间距 8。

## 8. 中性色一律走 ThemeResource

文字、卡片底、分隔线、描边**不用硬编码色值**，一律 `ThemeResource`（`TextFillColorPrimaryBrush` / `TextFillColorSecondaryBrush` / `TextFillColorTertiaryBrush` / `CardBackgroundFillColorDefaultBrush` / `CardStrokeColorDefaultBrush`）。玻璃底/亮描边/氛围光走 `App.xaml` 自定义主题资源（`AppGlassFillBrush` / `AppGlassStrokeBrush` / `AppAmbientCoolBrush` / `AppAmbientWarmBrush`），同样分明暗两套、经 `ThemeResource` 取用。

只有**状态色、来源色、指标色**是固定值，因为它们在明暗主题下要表达同一个语义。

## 9. 系统版本差异

Win10 与 Win11 的视觉能力不同，降级规则记在 `runtime-pitfalls.md`：Mica 不支持会出双标题栏（§13）、小组件在 Win10 上圆角与投影表现不同（§14）、任务栏贴片只能靠 `SetWindowPos(HWND_BOTTOM)` 钉住（§15）。

**改视觉前先在两套系统上各看一眼**，本机只有一套系统时，把未验证的那一半写进 BACKLOG，不要当成已完成。

## 10. 不要做的

- 不加按设备 / 按品牌的自定义颜色（§1）。
- 不给电量状态加第五档，或改阈值（阈值只有 `UiPalette.BatteryLevel` 一处）。
- 不用颜色作为唯一的信息载体：徽标要带文字，图表要有数值。
- 不为了"好看"改状态色值——那是告警语义，不是装饰。
- 不新增字号档位或卡片样式，除非现有六档 + 两种卡片确实表达不了。

## 11. 主窗口毛玻璃布局（2026-12-24，2026-12-25 通透改版）

目标：接近苹果的「桌面壁纸透出并被模糊 + 细亮描边玻璃卡片 + 底部悬浮玻璃导航」，同时守住 Win10/Win11 与 WASDK 1.7 的能力边界。

| 层 | 做法 |
|---|---|
| 窗口底 | Auto 优先 Acrylic，用 `DesktopAcrylicController` 直接调参（`TintOpacity=0.10`、`LuminosityOpacity` 浅 0.72 / 深 0.48），让桌面壁纸与后方窗口明显透出；不支持再 Mica / 纯色。Root 在有材质时必须透明（`runtime-pitfalls.md` §13）。控制器在 `OnRootLoaded` 再挂一次，构造期内容岛尚未就绪。 |
| 内容区 | `ContentShell` 居中窄柱（`MaxWidth=780`、`HorizontalAlignment=Stretch`，四周 `16,4,16,6` 内边距），不铺满宽窗口；code-behind 按实际尺寸更新矩形 `Clip`，窗口压矮时页面溢出不会压到导航行。 |
| 底栏 | **独立布局行**（Root 第三行），结构上不可能遮挡内容；自绘胶囊（`AppDockFillBrush` 浅 30% 白 / 深 15% 白 + 圆角 32）+ 圆形图标按钮，描边用 `AppGlassStrokeBrush`；选中态浅色填充圆，未选中只留描边。WASDK 1.7 没有 `SystemBackdropElement`，元素级真·系统毛玻璃做不到，应用内半透底是当前档。 |
| 卡片 | `AppCardStyle` 用 `AppGlassFillBrush`（浅色 20% 白 / 深色 8% 白）+ `AppGlassStrokeBrush` 亮描边，模拟玻璃边缘高光（§7）；设置页、关于页卡片共用同一套，不再用实体 `CardBackgroundFillColorDefaultBrush`。 |
| 页面 | `Background=Transparent`，让窗口材质透上来；左右留白交给 `ContentShell`，设置页 / 关于页保留 `MaxWidth=720 / 640` 左对齐。 |

导航只有图标（悬停 ToolTip 给中文名）。状态色 / 来源色规则不变——毛玻璃只动壳，不动告警语义。
玻璃资源在 `Styles/GlassResources.xaml`（独立字典再合并，原因见 `build.md` §1）；不再铺蓝紫柔光氛围层，避免把玻璃洗白。

图表画布不设显式尺寸（`BatteryChartControl.Render` 只读 `ActualWidth/Height`）：显式尺寸会反过来撑大 Grid 期望尺寸，窗口缩小时缩不回去、溢出卡片压到导航。统计页整页包 `ScrollViewer`（`VerticalScrollBarVisibility="Hidden"`，上边距放 `ScrollViewer.Padding`）、图表卡 `MinHeight=240`：不显示滚动条，窗口压矮时仍可滚动而不是把图表挤没。
