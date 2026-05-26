## ADDED Requirements

### Requirement: 图标显示真实用量数据
TrayIconController 更新图标时 SHALL 从 UsageStore 获取所有 Provider 的 UsageResult，提取 session meter 和 weekly meter 的最大百分比，传递给 IconRenderer.RenderWithUsage。

#### Scenario: 有 Provider 数据时显示真实百分比
- **WHEN** UsageStore 中有至少一个 Provider 返回了有效 UsageResult
- **THEN** 图标主条高度反映所有 Provider 中 session meter 的最大百分比，副条反映 weekly meter 的最大百分比

#### Scenario: 无 Provider 数据时显示灰色空条
- **WHEN** UsageStore 为空或所有 Provider 返回错误
- **THEN** 图标显示灰色空条，表示暂无数据

### Requirement: 图标颜色随使用率变化
当使用率 >= 80% 时条形 SHALL 为红色，>= 50% 为黄色，< 50% 为绿色。

#### Scenario: 使用率低于 50%
- **WHEN** 最大使用百分比为 30%
- **THEN** 图标条形为绿色

#### Scenario: 使用率在 50%-80% 之间
- **WHEN** 最大使用百分比为 65%
- **THEN** 图标条形为黄色

#### Scenario: 使用率超过 80%
- **WHEN** 最大使用百分比为 90%
- **THEN** 图标条形为红色
