[简体中文](#zh-cn) · [English](#en)

<a id="zh-cn"></a>

# 虚拟桌宠模拟器 · 超模 MOD 限制清单

## 总纲

**MOD 可以简化操作、扩展玩法。让玩家跳过应有的条件和代价，直接获得收益、免除消耗或解锁进度，就属于超模。** 无论是修改存档、调用游戏接口、模拟点击还是编写 LPS，都按实际效果判断。

## 开发限制

- **不允许绕过正常结算获取收益或免除消耗。** 包括直接改钱、经验、属性或库存，锁定状态，加速计时，重复发放同一份奖励。可以设计有相应成本和使用条件的新物品、工作和 Buff。
- **不允许绕过购买和使用条件。** 从商店购买要扣款，从库存取用要扣数量。注意 `MW.TakeItem(food)` 会结算食用效果，但不会替插件扣款或扣库存。
- **不允许绕过日程规则自动开工。** 可以自制日程界面、编写排班和收益计算逻辑，并按日程规则启动活动。自动工作、学习须遵守对应套餐的有效期、等级和抽成。玩耍无需套餐，各活动仍受自身等级和倍率限制。
- **不允许伪造进度或绕过存档校验。** 包括虚报统计次数、强行解锁成就或照片、屏蔽超模检查、恢复已失效的 `HashCheck`。

插件含作弊功能时，请在该功能生效前调用 `MW.HashCheckOff();`。仅安装插件、打开设置或查看数据时无需调用。

<a id="formulas"></a>

## LPS 数值限制（Windows 本体）

### 食物、饮料、药品、礼物 · `food/*.lps`

**售价低于以下最低价即为超模。** 各项填单次使用的属性变化值，`Exp / 3` 取整数部分。

```text
推荐价 = (Exp / 3 + Strength / 5 + StrengthDrink / 3 + StrengthFood / 2 + Feeling / 6) / 3
       + Health + Likability × 10 + 各项 Buff 每小时推荐价之和 × BuffTime
最低价 = (推荐价 - 10) × 0.7
```

相同 Buff 键只计一次，`BuffTime` 单位为小时。插件可先调用 `food.CalRealPrice(MW)`，再用 `food.IsOverLoad()` 判断。存档校验开启时，免费商品不能增加经验。

### 工作、学习、玩耍 · `pet/*.lps` 中的 `work`

**基础收益超过上限，或收益评分超过消耗评分的 1.4 倍，均为超模。** 直接调用 `work.IsOverLoad()` 可检查两项，`work.FixOverLoad()` 可自动调整。

```text
L = LevelLimit，B = FinishBonus，M = abs(MoneyBase)
K = 工作取 1，学习和玩耍取 10
F = StrengthFood，D = StrengthDrink，H = Feeling
P(x) = sign(x) × abs(x)^1.5

基础收益上限 = (1.1 × min(L, 4000) + 10) × 1.2 × K / (1 + B)
收益评分 = ((M × (1 + B / 2) + 1) / K)^1.25
消耗评分 = 3 × (P(F)/3 + P(D)/4 + P(H)/4 + L/10 + P(F+D+H)/10)
```

检查时等级要求最低为 0，完成奖励比例限制在 0～2，玩耍增加心情时 `Feeling` 取负值。消耗评分 ≤ 0 也会判为超模。开启自动优化后，导入的等级要求最高按 200 计算。

### 日程套餐 · `text/SchedulePackage.lps`

**`Price` 是套餐价格系数。** 加载时 `PackageFull.FixOverLoad()` 会自动补足最低价。抽成达到 50% 时允许免费。

```text
计费天数 = 前 7 天按 100% + 第 8～14 天按 85% + 此后按 70%
抽成系数 = max(0, (0.5 - Commissions) / 0.3)^1.5
等级系数 = clamp(1.25 / LevelInNeed, 0.75, 1.25)
最低价 = 0.20 × 计费天数 / 7 × 抽成系数 × 等级系数 × 0.8，向上取到两位小数
```

---

<a id="en"></a>

# VPet · Mod Balance Rules

## General principle

**Mods can simplify controls and add new ways to play. A mod is overpowered if it lets players bypass requirements or costs to gain rewards, avoid resource use, or unlock progress.** The same rules apply to save edits, API calls, simulated clicks, and LPS files.

## Rules for mod developers

- **Respect the game's reward and cost calculations.** Do not edit money, XP, stats, or inventory directly, freeze stats, speed up timers, or pay out the same reward twice. You can add items, jobs, and buffs with appropriate costs and requirements.
- **Enforce purchase and use requirements.** Charge the player for shop purchases and deduct items used from inventory. `MW.TakeItem(food)` applies the effects of consuming the item. Your plugin must handle payment or inventory deduction separately.
- **Follow the scheduling rules when starting activities automatically.** You can build your own scheduling UI, plan activities, calculate earnings, and start activities under the same rules. Automated work and study must respect the relevant package's validity period, level requirements, and commission. Play requires no package. Activity level and multiplier limits still apply.
- **Do not falsify progress or bypass save verification.** This includes inflating statistics, forcing achievements or photos to unlock, disabling balance checks, or restoring an invalidated `HashCheck`.

If your plugin includes a cheat, call `MW.HashCheckOff();` before it takes effect. Installing the plugin, opening settings, or viewing data alone does not require this call.

## LPS balance limits (Windows)

### Food, drinks, medicine, and gifts · `food/*.lps`

**An item priced below the minimum is overpowered.** Use the stat changes for one use. Truncate `Exp / 3` toward zero.

```text
Recommended price = (Exp / 3 + Strength / 5 + StrengthDrink / 3 + StrengthFood / 2 + Feeling / 6) / 3
                  + Health + Likability × 10 + sum of hourly buff prices × BuffTime
Minimum price = (Recommended price - 10) × 0.7
```

Count each buff key once. `BuffTime` is in hours. In a plugin, call `food.CalRealPrice(MW)` before checking `food.IsOverLoad()`. Free items cannot grant XP while save verification is active.

### Work, study, and play · `work` entries in `pet/*.lps`

**An activity is overpowered if its base reward exceeds the cap or its reward score exceeds 1.4 times its cost score.** Call `work.IsOverLoad()` to check both limits or `work.FixOverLoad()` to adjust the activity automatically.

```text
L = LevelLimit, B = FinishBonus, M = abs(MoneyBase)
K = 1 for work, 10 for study and play
F = StrengthFood, D = StrengthDrink, H = Feeling
P(x) = sign(x) × abs(x)^1.5

Base reward cap = (1.1 × min(L, 4000) + 10) × 1.2 × K / (1 + B)
Reward score = ((M × (1 + B / 2) + 1) / K)^1.25
Cost score = 3 × (P(F)/3 + P(D)/4 + P(H)/4 + L/10 + P(F+D+H)/10)
```

The check sets a lower bound of 0 for the level requirement and limits the completion bonus to 0–2. Use a negative `Feeling` value when play improves mood. A cost score of 0 or less also fails the check. With automatic balancing enabled, the game caps imported level requirements at 200.

### Schedule packages · `text/SchedulePackage.lps`

**`Price` is the package price coefficient.** On load, `PackageFull.FixOverLoad()` raises any price below the minimum. Packages with a commission of 50% or more may be free.

```text
Billable days = 100% of days 1–7 + 85% of days 8–14 + 70% of subsequent days
Commission factor = max(0, (0.5 - Commissions) / 0.3)^1.5
Level factor = clamp(1.25 / LevelInNeed, 0.75, 1.25)
Minimum price = 0.20 × Billable days / 7 × Commission factor × Level factor × 0.8, rounded up to two decimal places
```
