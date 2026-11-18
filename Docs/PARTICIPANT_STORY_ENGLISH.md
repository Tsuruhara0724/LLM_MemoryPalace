# 参与者自写故事：英语词形与自动西语括注

中文 | [English](PARTICIPANT_STORY_ENGLISH.en.md)

当前流程：[IM-1.0 逐词独立助记](ISOLATED_MNEMONICS.md)。

## 使用流程

1. 每个目标词有一个英文输入框；各写一条独立故事，共 10–20 个英文词、1–2 句。
2. 每框校验自己的目标词、字数和句数；不再切割句子或手动分类。
3. 预览在第一次匹配到的实际英文词形后添加西语，例如 `forgot (olvidar)`。保留 `forgot`、`children` 等词形，不覆盖输入原文。
4. 全部填写有效后进入家具分配。VR、字幕、朗读读取完整逐词故事，包括第二句；西语括注继续使用现有西语语言标记发音。

LLM 条件也复用相同的英语标注流程，每词生成一条，不提供候选选择。重复预览或确认不会叠加括注。

## 识别范围及限制

- 支持离线表中的规则动词变化和不规则变化，如 `walked/walking`、`carried`、`forgot/forgotten/forgetting`、`ran/running`。
- 支持表中的规则/不规则复数及比较级/最高级，如 `birds`、`children`、`people`、`better/best`。
- 按词边界匹配，不在 `cart` 中匹配 `art`；不靠模糊拼写或词干截断猜词。不将 `hungry` 当作 `hunger`，也不将 `helpful` 当作 `help`。
- 这不是完整的 NLP 语义分析：同形异义、词性歧义仍需人工确认；系统不会判定故事中目标词的语义是否用对。
- 未收录词形保持原词精确匹配，不猜罕见变化。多词释义如 `look after` 暂只做完整短语匹配；`to forget` 的英文不定式提示词 `to` 可省略。
- 英语输入中的西语词不是新识别渠道。`olvidar` 不会被当作英文 `forget` 使用。

## 文本、导出与兼容性

`orderedItems[].originalStory` 精确保留每词英文原文及空白；`originalParticipantStory` 为参与者原文合集。`storySegment` 为完整的逐词学习文本，`fullStory` 用空行连接这些文本以兼容旧读取器和延迟测验。内容模式为 `isolated_mnemonic`，标注版本仍为 `english-span-es-v1`。新增字段随 VR 会话包和 JSON 导出保留。旧包原样加载，不自动改写；Quest 需要重新构建包含新代码的 APK。

## 离线数据与重建

使用 [AGID 格式/版权说明](https://wordlist.aspell.net/agid-readme/)及固定的[原始数据快照](https://raw.githubusercontent.com/chadsowald/agid-irony-parser/6814807058dee1b9694dac547f768cd7428474c2/AgidIronyParser.Tests/infl.txt)。只保留已知词性的小写词条，排除带疑问标记的词形以及 level >= 2 的罕见/推测形式；按 lemma 合并，压缩为 UTF-8 表。未复制第三方解析器代码。

- `Assets/Resources/EnglishInflections.bytes`：39,738 个 lemma 的派生表，压缩后 276,879 字节；首次使用时解压，之后只为用到的释义缓存匹配器。
- `Assets/Resources/EnglishInflectionsNotice.txt`：上游完整说明、版权及数据快照来源。
- `Tools/Build-EnglishInflections.ps1`：机械转换脚本，检查原始文件 SHA256 后再生成上述资源。

重建时将固定快照保存为 `.utmp/agid-source/infl.txt`，把官方说明页面保存为 `.utmp/agid-source/readme.html`，在项目目录运行 `./Tools/Build-EnglishInflections.ps1`。运行游戏不需要 Python、额外服务器或联网。

## 检查

非 Play 状态运行 Unity 菜单 **Tools > Memory Palace > Check Participant Story English**。检查规则/不规则词形、误匹配防护、只标注第一次出现、原文保留、逐词输入校验、固定词序、JSON 往返、旧格式加载、VR package 和朗读段解析。不进行网络请求、音频播放或 XR 初始化；此类工程检查不验证学习效果。

历史标注功能验证：在独立最小 Unity 项目中通过 **109 项**检查，完整 Runtime C# 编译通过（仅有原有未使用字段警告）。最终日志为忽略目录 `.utmp/participant-story-english-final.log`。同时核对了既有本地 Azure 混合语言 SSML 包装：它按西语目标词本身匹配，不依赖括注方向，无需为 `English (Spanish)` 修改该服务。未进行实时语音请求或 Quest 实机测试。
