<template>
  <div class="requests-page" v-loading="loading">
    <div class="page-header">
      <h2 class="page-title">
        <el-icon :size="22"><Document /></el-icon>
        申请管理
      </h2>
    </div>

    <el-tabs v-model="activeTab" type="border-card">
      <!-- Pending Votes Tab -->
      <el-tab-pane label="待投票" name="pending">
        <!-- Schedule requests -->
        <el-card shadow="hover" class="section-card" v-if="pendingRequests.length > 0">
          <template #header>
            <span>调班申请</span>
          </template>
          <el-table :data="pendingRequests" style="width: 100%" size="small">
            <el-table-column label="类型" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="requestTypeTag(row.requestType)" size="small">
                  {{ requestTypeText(row.requestType) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="requesterName" label="申请人" width="100" />
            <el-table-column prop="originalScheduleDate" label="原日期" width="120" align="center" />
            <el-table-column prop="targetDate" label="目标日期" width="120" align="center" />
            <el-table-column prop="targetMemberName" label="目标成员" width="100" />
            <el-table-column prop="reason" label="原因" min-width="150" show-overflow-tooltip />
            <el-table-column label="我的投票" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="myVoteTag(row)" size="small">
                  {{ myVoteText(row) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <template v-if="!hasMyVote(row)">
                  <el-button type="success" size="small" @click="handleVote(row, 'AGREE')">同意</el-button>
                  <el-button type="danger" size="small" @click="handleVote(row, 'DISAGREE')">不同意</el-button>
                </template>
                <span v-else class="voted-text">已投票</span>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- Pause votes -->
        <el-card shadow="hover" class="section-card" v-if="pendingPauses.length > 0">
          <template #header>
            <span>休假暂停投票</span>
          </template>
          <el-table :data="pendingPauses" style="width: 100%" size="small">
            <el-table-column prop="requesterName" label="发起人" width="100" />
            <el-table-column prop="startDate" label="开始日期" width="120" align="center" />
            <el-table-column prop="endDate" label="结束日期" width="120" align="center" />
            <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <el-button type="success" size="small" @click="handlePauseVote(row, 'AGREE')">同意</el-button>
                <el-button type="danger" size="small" @click="handlePauseVote(row, 'DISAGREE')">不同意</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <!-- Config change votes -->
        <el-card shadow="hover" class="section-card" v-if="pendingConfigChanges.length > 0">
          <template #header>
            <span>配置变更投票</span>
          </template>
          <el-table :data="pendingConfigChanges" style="width: 100%" size="small">
            <el-table-column label="变更类型" width="120">
              <template #default="{ row }">
                <el-tag type="warning" size="small">{{ configChangeText(row.changeType) }}</el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="proposerName" label="提议人" width="100" />
            <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <el-button type="success" size="small" @click="handleConfigVote(row, 'AGREE')">同意</el-button>
                <el-button type="danger" size="small" @click="handleConfigVote(row, 'DISAGREE')">不同意</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <el-empty v-if="pendingRequests.length === 0 && pendingPauses.length === 0 && pendingConfigChanges.length === 0"
          description="没有待投票的申请" :image-size="100" />
      </el-tab-pane>

      <!-- My Requests Tab -->
      <el-tab-pane label="我的申请" name="my">
        <el-card shadow="hover" class="section-card">
          <el-table :data="myRequests" style="width: 100%" v-if="myRequests.length > 0">
            <el-table-column label="类型" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="requestTypeTag(row.requestType)" size="small">
                  {{ requestTypeText(row.requestType) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="状态" width="110" align="center">
              <template #default="{ row }">
                <el-tag :type="requestStatusTag(row.status)" size="small">
                  {{ requestStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="createdAt" label="创建日期" width="170" align="center">
              <template #default="{ row }">
                {{ formatDateTime(row.createdAt) }}
              </template>
            </el-table-column>
            <el-table-column label="投票进度" width="200">
              <template #default="{ row }">
                <el-progress
                  :percentage="voteProgress(row)"
                  :status="row.status === 'APPROVED' ? 'success' : row.status === 'REJECTED' ? 'exception' : undefined"
                  :format="() => agreedCount(row) + '/' + row.votes.length + ' 同意'"
                />
              </template>
            </el-table-column>
            <el-table-column prop="reason" label="原因" min-width="150" show-overflow-tooltip />
          </el-table>
          <el-empty v-else description="暂无我的申请" :image-size="80" />
        </el-card>
      </el-tab-pane>

      <!-- New Request Tab -->
      <el-tab-pane label="新建申请" name="create">
        <el-card shadow="hover" class="section-card create-card">
          <el-form
            ref="createFormRef"
            :model="createForm"
            :rules="createRules"
            label-width="100px"
            style="max-width: 600px;"
          >
            <el-form-item label="申请类型" prop="requestType">
              <el-select v-model="createForm.requestType" placeholder="请选择申请类型">
                <el-option label="请假" value="LEAVE" />
                <el-option label="延期" value="DEFER" />
                <el-option label="换班" value="SWAP" />
                <el-option label="提前打扫" value="ADVANCE" />
              </el-select>
            </el-form-item>

            <el-form-item label="目标日期" prop="targetDate" v-if="createForm.requestType === 'DEFER' || createForm.requestType === 'ADVANCE'">
              <el-date-picker
                v-model="createForm.targetDate"
                type="date"
                placeholder="选择日期"
                value-format="YYYY-MM-DD"
              />
            </el-form-item>

            <el-form-item label="目标成员" prop="targetMemberId" v-if="createForm.requestType === 'SWAP'">
              <el-select v-model="createForm.targetMemberId" placeholder="请选择换班成员">
                <el-option
                  v-for="member in otherMembers"
                  :key="member.memberId"
                  :label="member.displayName"
                  :value="member.memberId"
                />
              </el-select>
            </el-form-item>

            <el-form-item label="原因" prop="reason">
              <el-input
                v-model="createForm.reason"
                type="textarea"
                :rows="3"
                placeholder="请输入申请原因"
                maxlength="200"
                show-word-limit
              />
            </el-form-item>

            <el-form-item>
              <el-button type="primary" @click="handleCreateRequest" :loading="creating">
                <el-icon><Plus /></el-icon>
                提交申请
              </el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-tab-pane>

      <!-- Vote History Tab -->
      <el-tab-pane label="投票历史" name="history">
        <el-card shadow="hover" class="section-card">
          <el-table :data="voteHistory" style="width: 100%" v-if="voteHistory.length > 0">
            <el-table-column label="类型" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="requestTypeTag(row.requestType)" size="small">
                  {{ requestTypeText(row.requestType) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="requesterName" label="申请人" width="100" />
            <el-table-column label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag :type="requestStatusTag(row.status)" size="small">
                  {{ requestStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="reason" label="原因" min-width="150" show-overflow-tooltip />
            <el-table-column prop="createdAt" label="创建日期" width="170" align="center">
              <template #default="{ row }">
                {{ formatDateTime(row.createdAt) }}
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无投票历史" :image-size="80" />
        </el-card>
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormRules } from 'element-plus'
import { Document, Plus } from '@element-plus/icons-vue'
import { getPendingRequests, getMyRequests, createRequest, voteRequest } from '@/api/scheduleRequest'
import { getActivePauses, getAllPauses, votePause } from '@/api/vacationPause'
import { getPendingChanges, getAllChanges, voteConfigChange } from '@/api/configChange'
import { getMembers } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import type { ScheduleRequestResponse, VacationPauseResponse, ConfigChangeResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(true)
const creating = ref(false)
const activeTab = ref('pending')
const createFormRef = ref<FormInstance>()

const pendingRequests = ref<ScheduleRequestResponse[]>([])
const myRequests = ref<ScheduleRequestResponse[]>([])
const pendingPauses = ref<VacationPauseResponse[]>([])
const allPauses = ref<VacationPauseResponse[]>([])
const pendingConfigChanges = ref<ConfigChangeResponse[]>([])
const allConfigChanges = ref<ConfigChangeResponse[]>([])
const voteHistory = ref<ScheduleRequestResponse[]>([])
const otherMembers = ref<{ memberId: number; displayName: string }[]>([])

const createForm = reactive({
  requestType: '' as string,
  targetDate: '',
  targetMemberId: null as number | null,
  reason: ''
})

const createRules: FormRules = {
  requestType: [{ required: true, message: '请选择申请类型', trigger: 'change' }],
  reason: [{ required: true, message: '请输入原因', trigger: 'blur' }],
  targetDate: [{ required: true, message: '请选择目标日期', trigger: 'change' }],
  targetMemberId: [{ required: true, message: '请选择目标成员', trigger: 'change' }]
}

function requestTypeTag(type: string) {
  const map: Record<string, string> = {
    LEAVE: 'warning', DEFER: 'info', SWAP: '', ADVANCE: 'success'
  }
  return map[type] || 'info'
}

function requestTypeText(type: string) {
  const map: Record<string, string> = {
    LEAVE: '请假', DEFER: '延期', SWAP: '换班', ADVANCE: '提前'
  }
  return map[type] || type
}

function requestStatusTag(status: string) {
  const map: Record<string, string> = {
    PENDING: 'warning', APPROVED: 'success', REJECTED: 'danger'
  }
  return map[status] || 'info'
}

function requestStatusText(status: string) {
  const map: Record<string, string> = {
    PENDING: '投票中', APPROVED: '已通过', REJECTED: '已拒绝'
  }
  return map[status] || status
}

function configChangeText(type: string) {
  const map: Record<string, string> = {
    ALIAS: '修改别名', DEADLINE: '修改截止时间', PASSWORD: '修改密码',
    TEMPLATE: '修改模板', INTERVAL: '修改间隔', GRANULARITY: '修改颗粒度'
  }
  return map[type] || type
}

function myVoteTag(row: ScheduleRequestResponse) {
  const vote = row.votes?.find(v => v.voterName === roomStore.displayName)
  if (!vote || !vote.vote) return 'info'
  return vote.vote === 'AGREE' ? 'success' : 'danger'
}

function myVoteText(row: ScheduleRequestResponse) {
  const vote = row.votes?.find(v => v.voterName === roomStore.displayName)
  if (!vote || !vote.vote) return '未投票'
  return vote.vote === 'AGREE' ? '已同意' : '已拒绝'
}

function hasMyVote(row: ScheduleRequestResponse) {
  const vote = row.votes?.find(v => v.voterName === roomStore.displayName)
  return !!vote?.vote
}

function voteProgress(row: ScheduleRequestResponse) {
  if (!row.votes || row.votes.length === 0) return 0
  const agreed = row.votes.filter(v => v.vote === 'AGREE').length
  return Math.round((agreed / row.votes.length) * 100)
}

function agreedCount(row: ScheduleRequestResponse) {
  return row.votes?.filter(v => v.vote === 'AGREE').length || 0
}

function formatDateTime(dateStr: string) {
  if (!dateStr) return ''
  const d = new Date(dateStr)
  return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')} ${String(d.getHours()).padStart(2,'0')}:${String(d.getMinutes()).padStart(2,'0')}`
}

async function handleVote(row: ScheduleRequestResponse, vote: string) {
  try {
    await voteRequest(row.id, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote
    })
    ElMessage.success('投票成功')
    await loadPendingData()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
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
    await loadPendingData()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleConfigVote(row: ConfigChangeResponse, vote: string) {
  try {
    await voteConfigChange(row.id, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote
    })
    ElMessage.success('投票成功')
    await loadPendingData()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleCreateRequest() {
  if (!createFormRef.value) return
  await createFormRef.value.validate(async (valid) => {
    if (!valid) return
    creating.value = true
    try {
      await createRequest({
        roomCode: roomStore.roomCode,
        userToken: roomStore.userToken,
        requestType: createForm.requestType,
        targetDate: createForm.targetDate || undefined,
        targetMemberId: createForm.targetMemberId || undefined,
        reason: createForm.reason
      })
      ElMessage.success('申请已提交')
      // Reset form
      createForm.requestType = ''
      createForm.targetDate = ''
      createForm.targetMemberId = null
      createForm.reason = ''
      activeTab.value = 'my'
      await loadMyRequests()
    } catch (err: any) {
      ElMessage.error(err.message || '提交失败')
    } finally {
      creating.value = false
    }
  })
}

async function loadPendingData() {
  try {
    const [reqRes, pauseRes, configRes] = await Promise.all([
      getPendingRequests().catch(() => ({ data: [] })),
      getActivePauses().catch(() => ({ data: [] })),
      getPendingChanges().catch(() => ({ data: [] }))
    ])
    pendingRequests.value = reqRes.data || []
    pendingPauses.value = pauseRes.data || []
    pendingConfigChanges.value = configRes.data || []
  } catch (err) {
    // handle silently
  }
}

async function loadMyRequests() {
  try {
    const res = await getMyRequests()
    myRequests.value = res.data || []
  } catch (err) {
    myRequests.value = []
  }
}

async function loadHistory() {
  try {
    const res = await getPendingRequests()
    voteHistory.value = res.data || []
  } catch (err) {
    voteHistory.value = []
  }
}

async function loadData() {
  loading.value = true
  await Promise.all([loadPendingData(), loadMyRequests(), loadHistory()])
  loading.value = false
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadData()
})
</script>

<style scoped>
.requests-page {
  padding: 0;
}

.page-header {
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

.section-card {
  border-radius: 8px;
  margin-bottom: 16px;
}

.create-card {
  max-width: 700px;
}

.voted-text {
  color: #909399;
  font-size: 13px;
}
</style>
