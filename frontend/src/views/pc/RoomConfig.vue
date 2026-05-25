<template>
  <div class="room-config-page" v-loading="loading">
    <div class="page-header">
      <h2 class="page-title">
        <el-icon :size="22"><Setting /></el-icon>
        房间配置
      </h2>
      <el-tag :type="roomStore.roomInfo?.status === 'ACTIVE' ? 'success' : 'warning'" size="large">
        {{ roomStore.roomInfo?.status === 'ACTIVE' ? 'ACTIVE' : roomStore.roomInfo?.status }}
      </el-tag>
    </div>

    <el-tabs v-model="activeTab" type="border-card">
      <!-- Basic Info Tab -->
      <el-tab-pane label="基本信息" name="basic">
        <el-card shadow="hover" class="config-card">
          <template #header>
            <div class="card-header">
              <el-icon><InfoFilled /></el-icon>
              <span>房间信息</span>
            </div>
          </template>
          <el-descriptions :column="2" border v-if="roomStore.roomInfo">
            <el-descriptions-item label="房间号">
              {{ roomStore.roomInfo.roomCode }}
              <el-button text size="small" type="primary" @click="copyRoomCode">复制</el-button>
            </el-descriptions-item>
            <el-descriptions-item label="房间别名">
              <span v-if="roomStore.roomInfo.roomAlias">{{ roomStore.roomInfo.roomAlias }}</span>
              <span v-else class="empty-text">未设置</span>
              <el-button text size="small" type="primary" @click="openEditDialog('alias')">编辑</el-button>
            </el-descriptions-item>
            <el-descriptions-item label="状态">
              <el-tag :type="roomStore.roomInfo.status === 'ACTIVE' ? 'success' : 'warning'" size="small">
                {{ roomStore.roomInfo.status }}
              </el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="创建日期">
              {{ formatDate(roomStore.roomInfo.createdAt) }}
            </el-descriptions-item>
            <el-descriptions-item label="成员数量">
              {{ roomStore.roomInfo.memberCount }} 人（活跃：{{ roomStore.roomInfo.activeMemberCount }}）
            </el-descriptions-item>
            <el-descriptions-item label="打扫间隔">
              {{ roomStore.roomInfo.cleanIntervalDays }} 天
              <el-button text size="small" type="primary" @click="openEditDialog('interval')">编辑</el-button>
            </el-descriptions-item>
            <el-descriptions-item label="颗粒度">
              {{ roomStore.roomInfo.timeGranularity === 'DAILY' ? '每天' : '每次轮值' }}
            </el-descriptions-item>
            <el-descriptions-item label="截止时间">
              {{ roomStore.roomInfo.deadlineTime }}
              <el-button text size="small" type="primary" @click="openEditDialog('deadline')">编辑</el-button>
            </el-descriptions-item>
            <el-descriptions-item label="最大延期天数">
              {{ roomStore.roomInfo.maxDeferDays }} 天
            </el-descriptions-item>
            <el-descriptions-item label="房间密码">
              <span v-if="roomStore.roomInfo.roomPassword">已设置</span>
              <span v-else class="empty-text">未设置</span>
              <el-button text size="small" type="primary" @click="openEditDialog('password')">编辑</el-button>
            </el-descriptions-item>
          </el-descriptions>
          <el-empty v-else description="暂无房间信息" :image-size="80" />
        </el-card>

        <!-- Edit dialog -->
        <el-dialog
          v-model="editDialogVisible"
          :title="editDialogTitle"
          width="450px"
        >
          <el-form :model="editForm" @submit.prevent="handleSubmitEdit">
            <el-form-item :label="editFieldLabel">
              <el-input
                v-if="editType === 'alias'"
                v-model="editForm.value"
                placeholder="输入房间别名"
                maxlength="30"
              />
              <el-input
                v-else-if="editType === 'password'"
                v-model="editForm.value"
                placeholder="输入新密码（留空则取消密码）"
                type="password"
                show-password
                maxlength="20"
              />
              <el-time-picker
                v-else-if="editType === 'deadline'"
                v-model="editForm.value"
                format="HH:mm"
                value-format="HH:mm"
                placeholder="选择截止时间"
              />
              <el-input-number
                v-else-if="editType === 'interval'"
                v-model="editForm.value"
                :min="1"
                :max="30"
                controls-position="right"
              />
            </el-form-item>
          </el-form>
          <template #footer>
            <el-button @click="editDialogVisible = false">取消</el-button>
            <el-button type="primary" @click="handleSubmitEdit" :loading="editLoading">确认修改</el-button>
          </template>
        </el-dialog>
      </el-tab-pane>

      <!-- Member Management Tab -->
      <el-tab-pane label="成员管理" name="members">
        <el-card shadow="hover" class="config-card">
          <template #header>
            <div class="card-header">
              <el-icon><UserFilled /></el-icon>
              <span>成员列表</span>
              <el-tag size="small" style="margin-left: 8px;">{{ memberList.length }} 人</el-tag>
            </div>
          </template>
          <el-table :data="memberList" style="width: 100%" v-if="memberList.length > 0">
            <el-table-column prop="displayName" label="名称" min-width="120" />
            <el-table-column label="角色" width="100" align="center">
              <template #default="{ row, $index }">
                <el-tag :type="$index === 0 ? 'danger' : 'primary'" size="small">
                  {{ $index === 0 ? '创建者' : '成员' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="joinOrder" label="加入顺序" width="80" align="center" />
            <el-table-column label="状态" width="80" align="center">
              <template #default="{ row }">
                <el-tag :type="(row as any).isActive !== false ? 'success' : 'info'" size="small">
                  {{ (row as any).isActive !== false ? '活跃' : '不活跃' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="加入日期" width="120" align="center">
              <template #default="{ row }">
                {{ (row as any).joinDate ? formatDate((row as any).joinDate) : '-' }}
              </template>
            </el-table-column>
            <el-table-column label="操作" width="140" align="center" fixed="right" v-if="roomStore.isCreator">
              <template #default="{ row, $index }">
                <el-popconfirm
                  v-if="$index > 0"
                  title="确定要踢出该成员吗？"
                  confirm-button-text="确定"
                  cancel-button-text="取消"
                  @confirm="handleKickMember(row.memberId)"
                >
                  <template #reference>
                    <el-button type="danger" size="small" text>踢出</el-button>
                  </template>
                </el-popconfirm>
                <span v-else class="creator-text">创建者</span>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无成员数据" :image-size="80" />
        </el-card>
      </el-tab-pane>

      <!-- Task Templates Tab -->
      <el-tab-pane label="任务模板" name="templates">
        <el-card shadow="hover" class="config-card">
          <template #header>
            <div class="card-header">
              <el-icon><List /></el-icon>
              <span>打扫项目模板</span>
              <el-button type="primary" size="small" style="margin-left: auto;" @click="addTemplateDialogVisible = true">
                <el-icon><Plus /></el-icon>
                添加模板
              </el-button>
            </div>
          </template>
          <el-table :data="templateList" style="width: 100%" v-if="templateList.length > 0">
            <el-table-column prop="name" label="项目名称" min-width="150" />
            <el-table-column label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="row.isActive ? 'success' : 'info'" size="small">
                  {{ row.isActive ? '启用' : '禁用' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="创建日期" width="170" align="center">
              <template #default="{ row }">
                {{ formatDate(row.createdAt) }}
              </template>
            </el-table-column>
            <el-table-column label="操作" width="100" align="center" fixed="right">
              <template #default="{ row }">
                <el-button
                  :type="row.isActive ? 'warning' : 'success'"
                  size="small"
                  text
                  @click="handleToggleTemplate(row)"
                >
                  {{ row.isActive ? '禁用' : '启用' }}
                </el-button>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无模板" :image-size="80" />
        </el-card>

        <!-- Add template dialog -->
        <el-dialog v-model="addTemplateDialogVisible" title="添加打扫项目" width="450px">
          <el-form @submit.prevent="handleAddTemplate">
            <el-form-item label="项目名称">
              <el-input
                v-model="newTemplateName"
                placeholder="输入项目名称"
                maxlength="30"
              />
            </el-form-item>
          </el-form>
          <template #footer>
            <el-button @click="addTemplateDialogVisible = false">取消</el-button>
            <el-button type="primary" @click="handleAddTemplate" :loading="addingTemplate">添加</el-button>
          </template>
        </el-dialog>
      </el-tab-pane>

      <!-- Pause Records Tab -->
      <el-tab-pane label="暂停记录" name="pauses">
        <el-card shadow="hover" class="config-card">
          <template #header>
            <div class="card-header">
              <el-icon><VideoPause /></el-icon>
              <span>暂停记录</span>
            </div>
          </template>
          <el-table :data="allPauseRecords" style="width: 100%" v-if="allPauseRecords.length > 0">
            <el-table-column prop="startDate" label="开始日期" width="120" align="center" />
            <el-table-column prop="endDate" label="结束日期" width="120" align="center" />
            <el-table-column label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="pauseStatusTag(row.status)" size="small">
                  {{ pauseStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="requesterName" label="申请人" width="100" />
            <el-table-column label="投票进度" min-width="180">
              <template #default="{ row }">
                <el-progress
                  :percentage="row.votes ? Math.round((row.votes.filter((v: any) => v.vote === 'AGREE').length / row.votes.length) * 100) : 0"
                  :status="row.status === 'APPROVED' ? 'success' : row.status === 'REJECTED' ? 'exception' : undefined"
                  v-if="row.status === 'PENDING'"
                />
                <span v-else>-</span>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="160" align="center" fixed="right" v-if="roomStore.isCreator">
              <template #default="{ row }">
                <template v-if="row.status === 'PENDING'">
                  <el-button type="success" size="small" @click="handlePauseVote(row, 'AGREE')">同意</el-button>
                  <el-button type="danger" size="small" @click="handlePauseVote(row, 'DISAGREE')">拒绝</el-button>
                </template>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无暂停记录" :image-size="80" />
        </el-card>
      </el-tab-pane>

      <!-- Config Changes Tab -->
      <el-tab-pane label="配置变更" name="changes">
        <el-card shadow="hover" class="config-card">
          <template #header>
            <div class="card-header">
              <el-icon><EditPen /></el-icon>
              <span>配置变更记录</span>
            </div>
          </template>
          <el-table :data="allConfigChangeRecords" style="width: 100%" v-if="allConfigChangeRecords.length > 0">
            <el-table-column label="变更类型" width="120">
              <template #default="{ row }">
                <el-tag type="warning" size="small">{{ configChangeTypeText(row.changeType) }}</el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="proposerName" label="提议人" width="100" />
            <el-table-column label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="changeStatusTag(row.status)" size="small">
                  {{ changeStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="投票进度" min-width="180">
              <template #default="{ row }">
                <el-progress
                  :percentage="row.votes ? Math.round((row.votes.filter((v: any) => v.vote === 'AGREE').length / row.votes.length) * 100) : 0"
                  :status="row.status === 'APPROVED' ? 'success' : row.status === 'REJECTED' ? 'exception' : undefined"
                  v-if="row.status === 'PENDING'"
                />
                <span v-else>-</span>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <template v-if="row.status === 'PENDING'">
                  <el-button type="success" size="small" @click="handleConfigChangeVote(row, 'AGREE')">同意</el-button>
                  <el-button type="danger" size="small" @click="handleConfigChangeVote(row, 'DISAGREE')">拒绝</el-button>
                </template>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无配置变更记录" :image-size="80" />
        </el-card>
      </el-tab-pane>

      <!-- Danger Zone Tab -->
      <el-tab-pane label="危险操作" name="danger">
        <el-card shadow="hover" class="config-card danger-card">
          <template #header>
            <div class="card-header">
              <el-icon color="#F56C6C"><WarningFilled /></el-icon>
              <span style="color: #F56C6C;">危险操作</span>
            </div>
          </template>

          <el-alert
            title="以下操作不可撤销，请谨慎操作"
            type="error"
            :closable="false"
            show-icon
            class="danger-alert"
          />

          <div class="danger-actions">
            <div class="danger-item" v-if="roomStore.isCreator">
              <div class="danger-info">
                <h4 class="danger-title">
                  <el-icon color="#F56C6C"><CircleClose /></el-icon>
                  解散房间
                </h4>
                <p class="danger-desc">解散后将无法恢复，所有数据将被永久删除。建议先导出数据备份。</p>
              </div>
              <el-popconfirm
                title="确定要解散房间吗？此操作不可撤销！"
                confirm-button-text="我确定解散"
                cancel-button-text="取消"
                @confirm="showDissolveConfirm = true"
              >
                <template #reference>
                  <el-button type="danger" size="default">解散房间</el-button>
                </template>
              </el-popconfirm>
            </div>

            <el-divider />

            <div class="danger-item" v-if="!roomStore.isCreator">
              <div class="danger-info">
                <h4 class="danger-title">
                  <el-icon color="#E6A23C"><SwitchButton /></el-icon>
                  退出房间
                </h4>
                <p class="danger-desc">退出后需要重新加入房间。如果你是唯一的审核人，请谨慎操作。</p>
              </div>
              <el-popconfirm
                title="确定要退出房间吗？"
                confirm-button-text="确定退出"
                cancel-button-text="取消"
                @confirm="handleLeaveRoom"
              >
                <template #reference>
                  <el-button type="warning" size="default">退出房间</el-button>
                </template>
              </el-popconfirm>
            </div>
          </div>
        </el-card>

        <!-- Second dissolve confirmation -->
        <el-dialog
          v-model="showDissolveConfirm"
          title="最终确认"
          width="400px"
          :close-on-click-modal="false"
        >
          <el-alert
            title="此操作将永久删除该房间及其所有关联数据，无法恢复！"
            type="error"
            :closable="false"
            show-icon
          />
          <div style="margin-top: 16px; text-align: center;">
            <p style="color: #606266; margin-bottom: 16px;">
              请输入房间号 <strong>{{ roomStore.roomCode }}</strong> 确认：
            </p>
            <el-input v-model="dissolveConfirmCode" placeholder="输入房间号确认" />
          </div>
          <template #footer>
            <el-button @click="showDissolveConfirm = false; dissolveConfirmCode = ''">取消</el-button>
            <el-button
              type="danger"
              :disabled="dissolveConfirmCode !== roomStore.roomCode"
              :loading="dissolving"
              @click="handleDissolveRoom"
            >
              确认解散
            </el-button>
          </template>
        </el-dialog>
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  Setting, InfoFilled, UserFilled, List, VideoPause, EditPen,
  WarningFilled, CircleClose, SwitchButton, Plus
} from '@element-plus/icons-vue'
import { getRoomInfo, kickMember, leaveRoom } from '@/api/room'
import { getTemplates, addTemplates } from '@/api/template'
import { getAllPauses, votePause } from '@/api/vacationPause'
import { getAllChanges, voteConfigChange, proposeChange } from '@/api/configChange'
import { useRoomStore } from '@/stores/room'
import type { TemplateResponse, VacationPauseResponse, ConfigChangeResponse, MemberInfo } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(true)
const activeTab = ref('basic')
const memberList = ref<MemberInfo[]>([])
const templateList = ref<TemplateResponse[]>([])
const allPauseRecords = ref<VacationPauseResponse[]>([])
const allConfigChangeRecords = ref<ConfigChangeResponse[]>([])

// Edit dialog state
const editDialogVisible = ref(false)
const editType = ref('')
const editLoading = ref(false)
const editForm = reactive({ value: '' as any })

// Template add dialog
const addTemplateDialogVisible = ref(false)
const newTemplateName = ref('')
const addingTemplate = ref(false)

// Danger zone
const showDissolveConfirm = ref(false)
const dissolveConfirmCode = ref('')
const dissolving = ref(false)

const editDialogTitle = computed(() => {
  const map: Record<string, string> = {
    alias: '编辑房间别名',
    password: '修改房间密码',
    deadline: '修改截止时间',
    interval: '修改打扫间隔'
  }
  return map[editType.value] || '编辑'
})

const editFieldLabel = computed(() => {
  const map: Record<string, string> = {
    alias: '房间别名',
    password: '房间密码',
    deadline: '截止时间',
    interval: '打扫间隔（天）'
  }
  return map[editType.value] || ''
})

function formatDate(dateStr: string) {
  if (!dateStr) return '-'
  const d = new Date(dateStr)
  return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`
}

function pauseStatusTag(status: string) {
  const map: Record<string, string> = {
    PENDING: 'warning', APPROVED: 'success', REJECTED: 'danger'
  }
  return map[status] || 'info'
}

function pauseStatusText(status: string) {
  const map: Record<string, string> = {
    PENDING: '投票中', APPROVED: '已通过', REJECTED: '已拒绝'
  }
  return map[status] || status
}

function configChangeTypeText(type: string) {
  const map: Record<string, string> = {
    ALIAS: '修改别名', DEADLINE: '修改截止时间', PASSWORD: '修改密码',
    TEMPLATE: '修改模板', INTERVAL: '修改间隔', GRANULARITY: '修改颗粒度'
  }
  return map[type] || type
}

function changeStatusTag(status: string) {
  const map: Record<string, string> = {
    PENDING: 'warning', APPROVED: 'success', REJECTED: 'danger'
  }
  return map[status] || 'info'
}

function changeStatusText(status: string) {
  const map: Record<string, string> = {
    PENDING: '投票中', APPROVED: '已通过', REJECTED: '已拒绝'
  }
  return map[status] || status
}

function copyRoomCode() {
  navigator.clipboard?.writeText(roomStore.roomCode).then(() => {
    ElMessage.success('房间号已复制')
  }).catch(() => {
    ElMessage.info(`房间号: ${roomStore.roomCode}`)
  })
}

function openEditDialog(type: string) {
  editType.value = type
  editForm.value = ''

  if (type === 'deadline' && roomStore.roomInfo) {
    editForm.value = roomStore.roomInfo.deadlineTime
  } else if (type === 'interval' && roomStore.roomInfo) {
    editForm.value = roomStore.roomInfo.cleanIntervalDays
  } else if (type === 'alias' && roomStore.roomInfo) {
    editForm.value = roomStore.roomInfo.roomAlias || ''
  }

  editDialogVisible.value = true
}

async function handleSubmitEdit() {
  editLoading.value = true
  try {
    const changeTypeMap: Record<string, string> = {
      alias: 'ALIAS',
      password: 'PASSWORD',
      deadline: 'DEADLINE',
      interval: 'INTERVAL'
    }

    const detailMap: Record<string, any> = {
      alias: { roomAlias: editForm.value },
      password: { roomPassword: editForm.value || null },
      deadline: { deadlineTime: editForm.value },
      interval: { cleanIntervalDays: editForm.value }
    }

    await proposeChange({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      changeType: changeTypeMap[editType.value],
      changeDetail: detailMap[editType.value]
    })

    ElMessage.success('变更提案已提交，等待投票')
    editDialogVisible.value = false
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  } finally {
    editLoading.value = false
  }
}

async function handleKickMember(targetMemberId: number) {
  try {
    await kickMember({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      targetMemberId
    })
    ElMessage.success('已踢出成员')
    await loadAllData()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleToggleTemplate(row: TemplateResponse) {
  // Templates are toggled through config change proposals
  ElMessage.info('模板变更需要通过配置变更提案进行')
}

async function handleAddTemplate() {
  if (!newTemplateName.value.trim()) {
    ElMessage.warning('请输入项目名称')
    return
  }
  addingTemplate.value = true
  try {
    await addTemplates({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      names: [newTemplateName.value.trim()]
    })
    ElMessage.success('模板已添加')
    newTemplateName.value = ''
    addTemplateDialogVisible.value = false
    await loadTemplates()
  } catch (err: any) {
    ElMessage.error(err.message || '添加失败')
  } finally {
    addingTemplate.value = false
  }
}

async function handlePauseVote(row: VacationPauseResponse, vote: string) {
  try {
    await votePause(row.id, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote
    })
    ElMessage.success('投票成功')
    await loadPauses()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleConfigChangeVote(row: ConfigChangeResponse, vote: string) {
  try {
    await voteConfigChange(row.id, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote
    })
    ElMessage.success('投票成功')
    await loadConfigChanges()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleLeaveRoom() {
  try {
    await leaveRoom(roomStore.roomCode, roomStore.userToken)
    roomStore.clearAuth()
    ElMessage.success('已退出房间')
    router.push('/pc/join')
  } catch (err: any) {
    ElMessage.error(err.message || '退出失败')
  }
}

async function handleDissolveRoom() {
  dissolving.value = true
  try {
    // The dissolve API should be called from room module
    const { dissolveRoom } = await import('@/api/room')
    await dissolveRoom({ roomCode: roomStore.roomCode, userToken: roomStore.userToken })
    roomStore.clearAuth()
    ElMessage.success('房间已解散')
    router.push('/pc/join')
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  } finally {
    dissolving.value = false
    showDissolveConfirm.value = false
    dissolveConfirmCode.value = ''
  }
}

async function loadTemplates() {
  try {
    const res = await getTemplates()
    templateList.value = res.data || []
  } catch (err) {
    templateList.value = []
  }
}

async function loadPauses() {
  try {
    const res = await getAllPauses()
    allPauseRecords.value = res.data || []
  } catch (err) {
    allPauseRecords.value = []
  }
}

async function loadConfigChanges() {
  try {
    const res = await getAllChanges()
    allConfigChangeRecords.value = res.data || []
  } catch (err) {
    allConfigChangeRecords.value = []
  }
}

async function loadAllData() {
  loading.value = true
  try {
    await Promise.all([
      loadRoomInfo(),
      loadTemplates(),
      loadPauses(),
      loadConfigChanges()
    ])
  } finally {
    loading.value = false
  }
}

async function loadRoomInfo() {
  try {
    const res = await getRoomInfo(roomStore.roomCode)
    roomStore.setRoomInfo(res.data)
    // In production, a separate API would fetch members
    memberList.value = []
  } catch (err: any) {
    ElMessage.error(err.message || '加载房间信息失败')
  }
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadAllData()
})
</script>

<style scoped>
.room-config-page {
  padding: 0;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
}

.page-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 22px;
  color: #303133;
  margin: 0;
}

.config-card {
  border-radius: 8px;
  margin-bottom: 16px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
  font-size: 15px;
}

.empty-text {
  color: #C0C4CC;
  font-style: italic;
}

.creator-text {
  color: #C0C4CC;
  font-size: 13px;
}

/* Danger zone */
.danger-card {
  border: 1px solid #fde2e2;
}

.danger-alert {
  margin-bottom: 20px;
}

.danger-actions {
  display: flex;
  flex-direction: column;
}

.danger-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  padding: 12px 0;
}

.danger-info {
  flex: 1;
}

.danger-title {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 15px;
  color: #303133;
  margin: 0 0 6px;
}

.danger-desc {
  font-size: 13px;
  color: #909399;
  margin: 0;
  line-height: 1.6;
}
</style>
