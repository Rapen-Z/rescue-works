# CrazyGames 合规与发行验证

核对日期：2026-12-15。以提交当天官方原文为准；本页不是平台审核承诺。

## 官方规定/指导
- Technical：总文件大小上限250MB、1500个文件；初始下载不超过50MB，移动首页资格初始下载不超过20MB。SDK已集成时首屏下载按首次实际进入可玩状态的Gameplay Start衡量；Basic SDK可选，Full SDK必需。无SDK时按总文件衡量首屏。复核外部加载、浏览器、用户同意和移动端资格。https://docs.crazygames.com/requirements/technical/
- Gameplay：可读、响应式 iframe、英文、本质物理在不同刷新率下稳定。检查官方列出 907×510、1216×684、1077×606、821×462、1366×768、1920×1080、1536×864、1280×720、800×450、1080×607（按支持设备适用）。https://docs.crazygames.com/requirements/gameplay/
- Quality：直接进入可操作的引导、可跳过、少文字、清晰目标与操作、独特玩法、专业视觉。https://docs.crazygames.com/requirements/quality/
- Basic Launch：自2026-11-23起新开始/重启的测试使用平均游玩时长、D1留存、转化、CTR四项。测试至少7天且至少500次游玩；未达500次时21天自动结束。实际看后台数据及当期口径，非自行设定硬通过线。https://docs.crazygames.com/resources/basic-launch-metrics/
- 其他提交前需复核： https://docs.crazygames.com/requirements/intro/ 、https://docs.crazygames.com/requirements/ads/ 、https://docs.crazygames.com/requirements/game-covers/ 、https://docs.crazygames.com/sdk/intro/ 、https://docs.crazygames.com/resources/data-dictionary/ 、https://docs.crazygames.com/faq/ 。如链接迁移，从官方目录寻找实际页面。使用平台 Preview 实测；Basic 版本不启用广告或内购，Full 版本依官方要求做广告、存档、登录等适用项。禁止虚假 GameplayStart、模拟玩家、诱导点击及未经允许的外链。

## 本项目内部目标（非官方审核硬线）
首屏≤15MB；Web总包≤100MB（满足真实分包/SDK口径时）；文件尽量<800；10Mbps/100ms 冷启动≤10秒目标；常规桌面60FPS、低配稳定30FPS目标；记录 P50/P95帧时间、峰值内存（工具可测时）、加载瀑布、硬件、浏览器、构建压缩口径。不同尺寸、DPR、60/144/165Hz、页面失焦、存档、音频和触屏实测；无设备时标未测，不把模拟当实机。

真实玩家指标内部目标：平均15–20分钟、D1 15–20%、有效游玩转化≥85%、CTR争取同类测试前20%。均不是已测结果，不保证通过。试玩样本20–30位条件允许时实施；记录样本数、分母、设备、观察方式、次日实际回访，不把意愿/自动化数据当留存。CTR只用真实曝光计算；封面盲测只是辅助。没有用户许可不要自行接入第三方追踪。

Steam 另立项： https://partner.steamgames.com/steamdirect 、https://partner.steamgames.com/doc/gettingstarted/contentsurvey 。查重、授权、AI披露、付费需求和平台约束，最终用户批准后再交费与正式发行。
