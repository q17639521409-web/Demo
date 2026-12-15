---
name: vueui-auth-integration
description: VueUI 后台管理前端（Vue3 + TS + Element Plus + Pinia）的登录权限体系与后端对接指南。当用户要为 VueUI 项目（C:\Achong\M\Project\GitHub\VueUI）对接真实后端登录/JWT 认证、动态菜单路由、按钮级权限（v-hasPerm）、用户/角色/菜单管理接口，或要从 Mock 切换到真实后端联调、排查 401/登录跳转/刷新丢路由/菜单不显示等认证权限问题时使用。
---

# VueUI 登录权限后端对接

## 项目位置与技术栈

- 项目根目录：`C:\Achong\M\Project\GitHub\VueUI`
- Vue 3.5 + TypeScript + Vite 5 + Element Plus + Pinia（persistedstate）+ vue-router 4 + axios
- 开发期用 vite-plugin-mock 模拟后端；**Mock 的 URL 与响应结构即真实后端契约**，切换后端时前端 api 层零改动。

## 认证权限架构（关键文件地图）

| 层 | 文件（相对 src/） | 职责 |
|---|---|---|
| 请求封装 | `utils/request.ts` | 自动附加 `Authorization: Bearer <token>`；剥离 `{code,message,data}` 外壳；HTTP 401 或业务码 401 → 清 token + `window.location.href='/login'` 整页跳转 |
| token 存储 | `utils/auth.ts` | localStorage，key 为 `VueUI-Token` |
| API 定义 | `api/auth.ts`、`api/types.ts` | 登录/用户信息/菜单/登出 4 个接口 + 全部 TS 契约类型 |
| 用户状态 | `store/modules/user.ts` | loginAction 存 token；仅持久化 token，userInfo/perms 每次刷新由守卫重拉（权限变更即时生效） |
| 权限状态 | `store/modules/permission.ts` | generateRoutesAction：并行拉 userinfo+menus → 遍历菜单树收集 button 节点 perms → 菜单转路由 addRoute('Layout', …) → 最后注册 404 兜底 |
| 路由守卫 | `router/guard.ts` | 无 token → 带 redirect 跳 /login；有 token 且路由未注册 → 生成路由后 `next({...to, replace:true})` 重进；拉取失败 → 重置回登录页 |
| 菜单转路由 | `router/permission.ts` | `import.meta.glob('../views/**/*.vue')` 懒加载映射；component 字符串解析规则见契约文档 |
| 按钮权限 | `directives/perm/hasPerm.ts`、`utils/perm.ts` | `v-hasPerm="'system:user:add'"`（数组为「或」）；`*:*:*` 超级通配；无权限直接移除 DOM |
| Mock 契约样板 | `mock/auth.ts`、`mock/menu.ts`、`mock/_utils.ts` | 内置账号 admin/123456（`*:*:*`）、user/123456（只读无按钮）；MENU_TREE 是后端下发菜单树的标准样例 |

## 对接工作流

1. **确认契约**：读 [references/api-contract.md](references/api-contract.md)，含全部接口的 URL/方法/入参/响应 JSON 样例、菜单树字段约定、401 语义、分页约定。后端必须严格按此实现，否则要同步改 `src/api/types.ts` 与拦截器。
2. **实现后端**：优先实现 4 个认证接口（`POST /api/auth/login`、`GET /api/auth/userinfo`、`GET /api/auth/menus`、`POST /api/auth/logout`），这是前端跑通的最小集。用户/角色/菜单管理 CRUD 可后续补齐。
3. **切换到真实后端**（前端只改配置，不改代码）：
   - `.env.development` 设 `VITE_APP_MOCK=false`
   - `vite.config.ts` 的 `server.proxy['/api'].target` 指向后端地址（默认 `http://localhost:5000`，微服务可按路径逐条分发，已有注释示例）
   - 重启 `npm run dev`
4. **联调验收**（按序检查）：
   - 登录成功 → localStorage 出现 `VueUI-Token`，跳转 redirect 或首页
   - 刷新页面 → 动态路由恢复、侧边栏菜单正常（守卫重拉 userinfo+menus）
   - 无权限账号 → 对应按钮不渲染（v-hasPerm）、菜单按角色过滤
   - token 过期/伪造 → 任意接口返回 401 → 前端整页回登录页
   - 登出 → 后端使 token 失效，前端清 token 与动态路由
5. **新增业务页面**：视图放 `src/views/<模块>/index.vue` → 后端菜单表加记录（component 填 `<模块>/index`）→ 按钮子节点填 perms → 页面按钮加 `v-hasPerm`。无需改路由代码。

## 后端实现硬性约定（易错点）

- 响应统一 `{ code: 200, message, data }`；**成功码必须是 200**，业务失败用非 200（如 500），token 无效用 401（HTTP 401 或 HTTP 200 + code 401 均被前端识别）。
- 登录响应 data 仅 `{ token }`（JWT 字符串）；请求头格式 `Authorization: Bearer <token>`。
- 菜单树 `path` 为**完整路径**（一级 `/system`、二级 `/system/user`），`name` 全局唯一大驼峰（作为路由 name，重复会 addRoute 覆盖）。
- `component` 三种取值：`'ParentView'`（目录占位）、`'system/user/index'`（对应 `src/views/system/user/index.vue`，不带 .vue 后缀）、`''`（button 节点）。写错会兜底渲染 404 组件并 console.warn。
- button 节点（type='button'）不生成路由，仅贡献 perms；权限标识格式 `模块:资源:动作`，超管下发 `*:*:*`。
- `GET /auth/menus` 必须按当前用户角色过滤后下发（前端侧边栏与路由都以此为数据源）；`/system/menu/list` 才是全量菜单（管理页用）。
- 前端 v-hasPerm 只是体验层控制，**后端每个接口必须独立鉴权**（JWT 校验 + perms 校验），不能信任前端。
- 分页参数 `page`（从 1 起）、`size`，响应 `{ list, total }`；删除用 `DELETE ?id=x`（query 传参，非路径参数）。
- 生产部署为 Nginx 同域反代 `/api`，无 CORS；开发期走 vite proxy，同样无 CORS。后端无需开跨域（除非直连调试）。