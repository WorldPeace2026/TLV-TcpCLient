# 📡 TLV-TcpClient — 基于自定义 TLV 二进制帧协议的 C# TCP 通信客户端

[![C#](https://img.shields.io/badge/Language-C%23%20WinForms-512BD4?style=flat-square&logo=dotnet)](https://github.com/WorldPeace2026/TLV-TcpCLient)
[![Protocol](https://img.shields.io/badge/Protocol-Custom%20TLV%20Framing-0A66C2?style=flat-square)](https://github.com/WorldPeace2026/TLV-TcpCLient)
[![Companion](https://img.shields.io/badge/Companion%20Server-Socket1__Server-2EA44F?style=flat-square)](https://github.com/WorldPeace2026/Socket1_Server_Base_demo_Begin_Program)

本项目是基于 **C# WinForms (`TcpClient` / `NetworkStream`)** 实现的工业级应用层协议验证客户端，采用自定义 **TLV（Type-Length-Value）定长包头二进制帧结构** 解决 TCP 面向字节流传输中的 **粘包（Sticky Packet）** 与 **半包（Half Packet）** 问题，并内置定时心跳保活与二进制文件流自动接收落盘能力。

> 🔗 **配套服务端仓库**：[WorldPeace2026/Socket1_Server_Base_demo_Begin_Program](https://github.com/WorldPeace2026/Socket1_Server_Base_demo_Begin_Program)

---

## ✨ 核心功能

- **接收缓冲区循环定界拆包**：先判读缓冲区是否攒够 `5 Bytes` 帧头（`1B Type + 4B Length`），再校验 `5 + PayloadLength` 是否完整到达，在高频并发收发或大包分片场景下确保数据帧 **100% 零错位还原**。
- **自动心跳保活（Keep-Alive）**：连接建立后启动后台 `Timer`，每 `3 秒` 自动封装并发送 `0x99` 心跳帧，配合服务端死链检测器维持长连接活性。
- **多类型指令分发**：内置消息与文件分流解析器，收到文本帧（`0x01`）自动解码渲染日志，收到文件帧（`0x02`）自动以时间戳命名落盘保存。
- **异常断连安全回收**：网络闪断或远端关闭套接字（`Read == 0`）时，自动停止心跳定时器并安全释放 `NetworkStream` 与连接句柄。

---

## 🛠️ TLV 二进制通信协议规范

```mermaid
flowchart LR
    A["TCP 字节流 Read(buf)"] --> B["追加至 List&lt;byte&gt; cache"]
    B --> C{"cache.Count >= 5 ?"}
    C -- 否: 等待半包后续字节 --> A
    C -- 是 --> D["解析 Head = cache[0]<br/>Length = Int32(cache[1..4])"]
    D --> E{"cache.Count >= 5 + Length ?"}
    E -- 否: 载荷未收齐 --> A
    E -- 是 --> F["切片提取 Payload<br/>按 Head 路由分发"]
    F --> G["cache.RemoveRange(0, 5 + Length)"]
    G --> C
```

| 字段段名 | 字节长度 | 类型/编码 | 说明 |
| :--- | :--- | :--- | :--- |
| **Type (Head)** | `1 Byte` | `uint8` | `0x01`：文本消息；`0x02`：二进制文件传输；`0x99`：客户端心跳探测帧 |
| **Length** | `4 Bytes` | `int32` (LE) | `Value` 载荷区的精确字节长度（由 `BitConverter` 编解码） |
| **Value (Payload)** | `N Bytes` | `byte[]` | 文本字节流（GBK 编码）或文件原始二进制内容 |

---

## 🚀 快速开始

1. 克隆本客户端与配套服务端仓库：
   ```bash
   git clone https://github.com/WorldPeace2026/TLV-TcpCLient.git
   git clone https://github.com/WorldPeace2026/Socket1_Server_Base_demo_Begin_Program.git
   ```
2. 使用 **Visual Studio 2019 / 2022** 分别打开服务端与本客户端解决方案编译启动。
3. 先在服务端开启端口监听，再在客户端填入目标 IP 与端口点击连接，即可测试高频文本收发、文件下发及 **Wireshark** 帧级抓包验证。
