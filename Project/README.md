# Texas Flip - 德州换牌扑克

一个基于德州扑克规则的创新多人在线扑克游戏，增加了独特的换牌机制。

## 游戏特色

- **5张手牌**：每位玩家拥有5张手牌（而非传统德州扑克的2张）
- **自由换牌**：玩家可以随时用自己的手牌交换其他玩家的手牌，无需对方同意
- **快节奏**：每回合5秒倒计时，超时自动弃牌
- **最多8人**：支持2-8人在线对战
- **实时同步**：基于 SignalR 的实时通信

## 技术栈

- **后端**: ASP.NET Core 8.0 + SignalR
- **前端**: HTML5 + CSS3 + Vanilla JavaScript
- **实时通信**: SignalR WebSocket
- **语言**: C#

## 项目结构

```
Project/
├── Models/              # 游戏数据模型
│   ├── Card.cs         # 扑克牌
│   ├── Player.cs       # 玩家
│   └── GameState.cs    # 游戏状态
├── Services/           # 业务逻辑
│   ├── GameService.cs  # 游戏服务
│   └── HandEvaluator.cs # 手牌评估
├── Hubs/               # SignalR 中心
│   └── GameHub.cs      # 游戏实时通信
├── BackgroundServices/ # 后台服务
│   └── GameTimerService.cs # 计时器服务
├── wwwroot/            # 前端静态文件
│   ├── index.html      # 主页面
│   ├── styles.css      # 样式表
│   └── app.js          # 前端逻辑
├── Program.cs          # 应用启动入口
├── appsettings.json    # 配置文件
└── TexasFlip.csproj    # 项目文件
```

## 快速开始

### 前置要求

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### 本地运行

1. **还原依赖**
   ```powershell
   dotnet restore
   ```

2. **运行应用**
   ```powershell
   dotnet run
   ```

3. **打开浏览器**
   - 访问: `http://localhost:5000` 或 `https://localhost:5001`
   - 在多个浏览器标签页中打开以模拟多人游戏

### 发布部署

1. **发布应用**
   ```powershell
   dotnet publish -c Release -o ./publish
   ```

2. **部署到云服务**
   - Azure App Service
   - AWS Elastic Beanstalk
   - 任何支持 ASP.NET Core 的服务器

## 游戏玩法

1. **加入游戏**：输入昵称加入游戏房间
2. **开始游戏**：至少2人时可点击"开始游戏"
3. **下注轮次**：按顺序进行弃牌、过牌、跟注、加注、全下操作
4. **换牌操作**：
   - 点击自己的一张手牌
   - 再点击其他玩家的一张牌背
   - 立即完成交换（只有你能看到换来的牌）
5. **摊牌**：最后比较牌型大小，决定胜负

## 配置说明

在 `appsettings.json` 中可调整游戏参数：

```json
{
  "GameSettings": {
    "MaxPlayers": 8,           // 最大玩家数
    "TurnTimeoutSeconds": 5,   // 回合超时（秒）
    "StartingChips": 1000,     // 起始筹码
    "SmallBlind": 10,          // 小盲注
    "BigBlind": 20,            // 大盲注
    "CardsPerPlayer": 5        // 每人手牌数
  }
}
```

## 开发说明

### 添加新功能

1. **修改游戏逻辑**：编辑 `Services/GameService.cs`
2. **添加网络消息**：在 `Hubs/GameHub.cs` 中添加新的 Hub 方法
3. **更新前端**：修改 `wwwroot/app.js` 处理新消息

### 调试技巧

- 使用浏览器开发者工具查看 SignalR 通信
- 在 `appsettings.Development.json` 中启用详细日志
- 多开浏览器窗口测试多人游戏

## 常见问题

**Q: 如何修改回合时间？**  
A: 修改 `appsettings.json` 中的 `TurnTimeoutSeconds` 值

**Q: 能否改为2张手牌？**  
A: 修改 `CardsPerPlayer` 为 2 即可

**Q: 如何限制换牌次数？**  
A: 需要在 `GameService.cs` 的 `SwapCard` 方法中添加计数逻辑

## 许可证

MIT License

## 作者

Created with ❤️ using GitHub Copilot
