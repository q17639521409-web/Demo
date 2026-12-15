# VueUI 后端接口契约（登录权限）

来源：`src/api/*.ts`、`src/api/types.ts`、`src/mock/*`（Mock 即契约样板）。
所有 URL 前缀 `/api`（`VITE_APP_BASE_API=/api`），下文省略前缀。

## 目录

1. 通用约定（响应外壳 / 认证头 / 401 语义 / 分页）
2. 认证接口（login / userinfo / menus / logout）
3. 菜单树契约（MenuVO 字段详解 + 完整样例）
4. 系统管理 CRUD（用户 / 角色 / 菜单）
5. 后端实现清单（.NET 参考）

## 1. 通用约定

### 响应外壳（所有接口，包括失败）

```json
{ "code": 200, "message": "操作成功", "data": {} }
```

- `code=200`：成功，前端拦截器直接把 `data` 交给调用方。
- `code=401`：登录失效（HTTP 状态 200 或 401 均可），前端清 token 并整页跳 `/login`。
- 其他非 200：业务失败，前端 ElMessage 弹出 `message`，Promise reject。
- 无返回数据的写操作 `data` 为 `null`。

### 认证头

除 `POST /auth/login` 外，所有接口都携带：

```
Authorization: Bearer <jwt-token>
```

token 无效/过期 → 返回 401。登出后旧 token 必须立即失效（服务端黑名单或短时效策略）。

### 分页

- 请求（query）：`page` 从 1 起、`size` 每页条数，可选 `keyword` 模糊搜索。
- 响应 `data`：`{ "list": [...], "total": 100 }`，total 为过滤后总条数。

## 2. 认证接口

### POST /auth/login

请求 body：

```json
{ "username": "admin", "password": "123456" }
```

成功 `data`：

```json
{ "token": "eyJhbGciOi...." }
```

失败：`{ "code": 500, "message": "用户名或密码错误", "data": null }`。
密码传输为明文（依赖 HTTPS），后端自行加盐哈希存储校验；如需加密传输须双端同步改造。

### GET /auth/userinfo

成功 `data`（UserInfoVO）：

```json
{ "id": 1, "username": "admin", "nickname": "超级管理员", "roles": ["admin"] }
```

`roles` 为角色 code 数组。注意：**此接口不返回 perms**，按钮权限一律从菜单树 button 节点收集。

### GET /auth/menus

成功 `data`：当前用户**按角色过滤后**的可见菜单树 `MenuVO[]`（含 button 节点），契约见第 3 节。
前端用它同时生成：侧边栏、动态路由、按钮权限集合。这是整个权限体系的核心接口。

### POST /auth/logout

无 body。使当前 token 失效，返回 `{ "code": 200, "message": "退出成功", "data": null }`。
前端登出失败也会本地清理，但后端仍应保证 token 失效。

## 3. 菜单树契约（MenuVO）

```ts
interface MenuVO {
  id: number
  parentId: number        // 根节点为 0
  name: string            // 路由 name：全局唯一、大驼峰，如 SystemUser
  title: string           // 侧边栏/面包屑显示名
  path: string            // 完整路径：一级 /system，二级 /system/user；button 为 ''
  component: string       // 见下方解析规则
  icon: string            // Element Plus 图标组件名，如 'Setting'、'User'（已全量注册）
  sort: number            // 同级排序，升序
  hidden: boolean         // true 则侧边栏隐藏（路由仍注册）
  type: 'dir' | 'menu' | 'button'
  perms?: string          // 仅 button：权限标识，如 system:user:add
  children?: MenuVO[]
}
```

### component 解析规则（src/router/permission.ts）

| component 值 | 解析结果 |
|---|---|
| `'ParentView'` 或 `''` | 目录占位组件（仅 router-view），用于 dir 节点 |
| `'Layout'` | 根布局（预留，一般不用下发） |
| `'system/user/index'` | 懒加载 `src/views/system/user/index.vue`（不带 .vue 后缀） |
| 其他不存在的值 | console.warn + 兜底 404 组件 |

### 节点类型行为

- `dir`：目录，component 用 `ParentView`，path 一级完整路径。
- `menu`：页面，component 指向 views 下真实文件。
- `button`：不生成路由、不显示；`perms` 被收集进用户权限集合，供 `v-hasPerm` 使用。`path`/`component`/`icon` 传空串，`hidden: true`。

### 权限标识约定

- 格式 `模块:资源:动作`，如 `system:user:add`、`system:role:delete`。
- 超级管理员：菜单树全量下发，且任意一个 button 的 perms 为 `*:*:*`（前端通配放行所有 v-hasPerm）。推荐做法：给超管角色附加一个 perms=`*:*:*` 的按钮节点，或后端保证全量按钮下发+前端集合含通配。Mock 的做法是 admin 账号 perms 含 `*:*:*` 时下发全量树。
- 普通用户：只下发有权看到的 menu 节点及其有权操作的 button 子节点。

### 完整样例（admin 可见树，摘自 src/mock/menu.ts 的 MENU_TREE）

```json
[
  {
    "id": 1, "parentId": 0, "name": "System", "title": "系统管理",
    "path": "/system", "component": "ParentView", "icon": "Setting",
    "sort": 1, "hidden": false, "type": "dir",
    "children": [
      {
        "id": 10, "parentId": 1, "name": "SystemUser", "title": "用户管理",
        "path": "/system/user", "component": "system/user/index", "icon": "User",
        "sort": 1, "hidden": false, "type": "menu",
        "children": [
          { "id": 101, "parentId": 10, "name": "SystemUserAdd", "title": "新增用户", "path": "", "component": "", "icon": "", "sort": 1, "hidden": true, "type": "button", "perms": "system:user:add" },
          { "id": 102, "parentId": 10, "name": "SystemUserEdit", "title": "编辑用户", "path": "", "component": "", "icon": "", "sort": 2, "hidden": true, "type": "button", "perms": "system:user:edit" },
          { "id": 103, "parentId": 10, "name": "SystemUserDelete", "title": "删除用户", "path": "", "component": "", "icon": "", "sort": 3, "hidden": true, "type": "button", "perms": "system:user:delete" }
        ]
      },
      { "id": 11, "parentId": 1, "name": "SystemRole", "title": "角色管理", "path": "/system/role", "component": "system/role/index", "icon": "UserFilled", "sort": 2, "hidden": false, "type": "menu", "children": [ "…button: system:role:add/edit/delete" ] },
      { "id": 12, "parentId": 1, "name": "SystemMenu", "title": "菜单管理", "path": "/system/menu", "component": "system/menu/index", "icon": "Menu", "sort": 3, "hidden": false, "type": "menu", "children": [ "…button: system:menu:add/edit/delete" ] }
    ]
  }
]
```

现有全部按钮权限标识：`system:user:add|edit|delete`、`system:role:add|edit|delete`、`system:menu:add|edit|delete`，以及通配 `*:*:*`。

## 4. 系统管理 CRUD

### 用户 /system/user

| 接口 | 方法 | 入参 | 成功 data |
|---|---|---|---|
| /system/user/list | GET | query: page, size, keyword?（匹配 username/nickname） | `{ list: UserVO[], total }` |
| /system/user | POST | body: UserVO（无 id/createdAt） | null；用户名重复返回 code 500 "用户名已存在" |
| /system/user | PUT | body: Partial\<UserVO\>（含 id） | null |
| /system/user | DELETE | query: id | null |

UserVO：

```json
{ "id": 1, "username": "admin", "nickname": "超级管理员", "phone": "13800000001", "email": "admin@example.com", "status": 1, "roleIds": [1], "createdAt": "2026-01-01 10:00:00" }
```

`status`：1 启用 / 0 停用；`roleIds` 关联角色 id 数组。新增用户时密码如何传递当前契约未定义（Mock 不校验），真实后端需补充 password 字段并同步前端表单。

### 角色 /system/role

| 接口 | 方法 | 入参 | 成功 data |
|---|---|---|---|
| /system/role/list | GET | query: page, size, keyword? | `{ list: RoleVO[], total }` |
| /system/role | POST | body: RoleVO（无 id） | null |
| /system/role | PUT | body: Partial\<RoleVO\>（含 id） | null |
| /system/role | DELETE | query: id | null |

RoleVO：

```json
{ "id": 1, "name": "超级管理员", "code": "admin", "remark": "全部权限", "menuIds": [1, 10, 101] }
```

`menuIds` 为该角色关联的菜单/按钮 id 集合——**角色-菜单关联即权限模型**：用户→角色→菜单(含按钮)→perms。

### 菜单 /system/menu

| 接口 | 方法 | 入参 | 成功 data |
|---|---|---|---|
| /system/menu/list | GET | 无（全量树，管理页用，不做角色过滤） | MenuVO[] |
| /system/menu | POST | body: MenuVO（无 id，parentId=0 为根） | null |
| /system/menu | PUT | body: Partial\<MenuVO\>（含 id） | null |
| /system/menu | DELETE | query: id | null |

## 5. 后端实现清单（.NET 参考）

最小可用后端（跑通登录权限闭环）：

1. `POST /api/auth/login`：校验账号 → 签发 JWT（含 sub=用户名/用户id，建议 exp ≤ 24h）→ 返回 `{code:200,data:{token}}`。
2. JWT Bearer 认证中间件：校验签名与有效期，失败返回 HTTP 401（body 也按外壳格式带 message）。
3. `GET /api/auth/userinfo`：从 token 取用户 → 返回 UserInfoVO。
4. `GET /api/auth/menus`：用户→角色→menuIds → 查菜单表 → 组树（parentId=0 为根，按 sort 排序）→ 下发。
5. `POST /api/auth/logout`：token 加入黑名单（或依赖短时效直接返回成功）。
6. 全局响应包装：统一 `{code,message,data}`；业务异常 → code 500 + message；未认证 → 401。
7. 表结构建议：user、role、menu、user_role、role_menu 五张表；menu 表字段与 MenuVO 一一对应。
8. 每个 system 接口按 perms 鉴权（如删除用户要求 `system:user:delete` 或 `*:*:*`）。

联调时前端配置：`.env.development` 的 `VITE_APP_MOCK=false`；`vite.config.ts` proxy target 指向后端（默认 http://localhost:5000）。后端监听地址与 proxy target 一致即可，无需 CORS。