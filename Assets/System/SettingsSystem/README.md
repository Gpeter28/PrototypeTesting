# 设置保存系统

用 `new SettingsStore("原型名")` 打开一个作用域。该作用域下用稳定的键名和固定的数据类型保存偏好。布尔、整数、浮点数及字符串分别使用 `GetBool/SetBool`、`GetInt/SetInt`、`GetFloat/SetFloat`、`GetString/SetString`。读取可提供默认值，`Contains` 检查键是否存在，`Remove` 单独重置一个设置。

每次写入都会通过 Unity PlayerPrefs 保存到当前本地用户。应在玩家确认更改时调用写入。运行时可缓存读出的值。

- **声音**　石誓城与潮汐钓场共用 `SoundSettings.Muted`。玩家按 M 或点击钓场的声音按钮会立即生效，再次打开场景或切换到另一个原型时继续沿用。其他音源可以订阅 `MuteChanged`，启用时读取当前值，停用时取消订阅。
- **自动换饵**　潮汐钓场按 B 或点击自动换饵按钮保存。首次载入旧钓鱼进度时自动读取其中的偏好。已保存的新设置优先。金币、科技树、渔获仍由钓鱼进度保存，每轮的持续诱鱼仍在出海时重置。

Unity 菜单 `Tools > Peter28 > Settings > Verify Settings Store` 验证作用域隔离、默认值、四种数据的写入与重读，以及单键重置。
