<template>
  <div class="room-config-page">
    <van-nav-bar
      title="房间配置"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <van-pull-refresh v-model="refreshing" @refresh="onRefresh">
      <van-cell-group inset title="房间信息">
        <van-cell title="房间码" :value="roomStore.roomCode" />
        <van-cell title="房间名" :value="roomStore.roomInfo?.roomAlias || '未设置'" />
        <van-cell title="状态">
          <template #value>
            <van-tag :type="roomStore.roomInfo?.status === 'ACTIVE' ? 'success' : 'warning'" size="small">
              {{ roomStore.roomInfo?.status === 'ACTIVE' ? '运行中' : '创建中' }}
            </van-tag>
          </template>
        </van-cell>
        <van-cell title="成员数" :value="String(roomStore.roomInfo?.memberCount || 0)" />
        <van-cell title="打扫周期" :value="`${roomStore.roomInfo?.cleanIntervalDays || 1}天`" />
        <van-cell title="时间粒度" :value="roomStore.roomInfo?.timeGranularity === 'HALF_DAY' ? '半天' : '按天'" />
        <van-cell title="截止时间" :value="roomStore.roomInfo?.deadlineTime || '23:00'" />
        <van-cell title="最大延期" :value="`${roomStore.roomInfo?.maxDeferDays || 30}天`" />
      </van-cell-group>

      <van-cell-group inset title="模板管理">
        <div v-if="templates.length > 0">
          <van-cell v-for="tpl in templates" :key="tpl.id">
            <template #title>
              <span>{{ tpl.name }}</span>
              <van-tag v-if="!tpl.isActive" type="danger" size="mini" style="margin-left: 6px">已禁用</van-tag>
            </template>
            <template #right-icon>
              <van-icon name="delete-o" color="#ee0a24" @click="handleRemoveTemplate(tpl.id)" v-if="isAdmin" />
            </template>
          </van-cell>
        </div>
        <van-empty v-else description="暂无模板" />
        <div class="add-tpl-wrapper" v-if="isAdmin">
          <van-field
            v-model="newTemplateName"
            placeholder="输入新模板名称"
            :rules="[{ required: true }]"
          >
            <template #button>
              <van-button size="small" type="primary" @click="handleAddTemplate">添加</van-button>
            </template>
          </van-field>
        </div>
      </van-cell-group>

      <van-cell-group inset title="房间设置" v-if="isAdmin">
        <van-cell
          title="修改截止时间"
          :value="pendingDeadline || roomStore.roomInfo?.deadlineTime || '23:00'"
          is-link
          @click="showDeadlinePicker = true"
        />
        <van-cell
          title="修改房间密码"
          is-link
          @click="showPasswordDialog = true"
        />
        <van-cell
          title="修改房间名称"
          is-link
          @click="showAliasDialog = true"
        />
      </van-cell-group>

      <van-cell-group inset title="节假日暂停" @click="$router.push('/m/vacation-pause')">
        <van-cell title="管理暂停" is-link />
      </van-cell-group>

      <van-cell-group v-if="configChanges.length > 0" inset title="待审批的配置变更">
        <div v-for="change in configChanges" :key="change.id" class="config-change-item">
          <van-cell>
            <template #title>
              <div class="cc-header">
                <van-tag type="warning" size="small">配置变更</van-tag>
                <span>{{ change.changeType }}</span>
              </div>
            </template>
            <template #label>
              <div class="cc-body">
                <span>提议人: {{ change.proposerName }}</span>
                <span class="cc-detail">{{ formatChangeDetail(change.changeDetail) }}</span>
                <div class="cc-votes" v-if="change.votes.length > 0">
                  {{ change.votes.filter(v => v.vote === 'APPROVE').length }}/{{ change.votes.length }} 已投票
                </div>
              </div>
            </template>
          </van-cell>
          <div class="cc-vote-buttons">
            <van-button size="small" type="success" @click="handleConfigVote(change.id, 'APPROVE')">同意</van-button>
            <van-button size="small" type="danger" @click="handleConfigVote(change.id, 'REJECT')">拒绝</van-button>
          </div>
        </div>
      </van-cell-group>

      <div class="danger-zone">
        <div class="section-title danger-title">危险操作</div>
        <van-cell-group inset>
          <van-cell title="解散房间" center @click="handleDismissRoom">
            <template #value>
              <span style="color: #ee0a24; font-size: 12px">不可恢复</span>
            </template>
          </van-cell>
        </van-cell-group>
      </div>

      <div class="bottom-spacer" />
    </van-pull-refresh>

    <van-popup v-model:show="showDeadlinePicker" position="bottom" round>
      <van-datetime-picker
        v-model="deadlinePickerValue"
        type="time"
        title="选择截止时间"
        @confirm="handleDeadlineConfirm"
        @cancel="showDeadlinePicker = false"
        :min-hour="0"
        :max-hour="23"
        :min-minute="0"
        :max-minute="59"
      />
    </van-popup>

    <van-dialog
      v-model:show="showPasswordDialog"
      title="修改房间密码"
      show-cancel-button
      @confirm="handlePasswordChange"
    >
      <div class="dialog-body">
        <van-field
          v-model="tempPassword"
          type="password"
          placeholder="输入新密码(留空则清除密码)"
        />
      </div>
    </van-dialog>

    <van-dialog
      v-model:show="showAliasDialog"
      title="修改房间名称"
      show-cancel-button
      @confirm="handleAliasChange"
    >
      <div class="dialog-body">
        <van-field
          v-model="tempAlias"
          placeholder="输入新房间名称"
        />
      </div>
    </van-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { showToast, showDialog } from 'vant'
import { getRoomInfo, dismissRoom } from '@/api/room'
import { getTemplates, addTemplates } from '@/api/template'
import { proposeChange, getPendingChanges, voteConfigChange } from '@/api/configChange'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import type {
  TemplateResponse,
  ConfigChangeResponse,
} from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const isAdmin = computed(() => roomStore.role === 'CREATOR' || roomStore.role === 'ADMIN')

const refreshing = ref(false)
const templates = ref<TemplateResponse[]>([])
const configChanges = ref<ConfigChangeResponse[]>([])
const newTemplateName = ref('')

const showDeadlinePicker = ref(false)
const deadlinePickerValue = ref(['23', '00'])
const pendingDeadline = ref('')

const showPasswordDialog = ref(false)
const tempPassword = ref('')

const showAliasDialog = ref(false)
const tempAlias = ref('')

onMounted(() => {
  loadData()
})

async function loadData() {
  await Promise.all([
    loadRoomInfo(),
    loadTemplates(),
    loadConfigChanges(),
  ])
}

async function loadRoomInfo() {
  try {
    const res = await getRoomInfo(roomStore.roomCode)
    roomStore.setRoomInfo(res.data)
  } catch {
    // silent
  }
}

async function loadTemplates() {
  try {
    const res = await getTemplates()
    templates.value = res.data || []
  } catch {
    templates.value = []
  }
}

async function loadConfigChanges() {
  try {
    const res = await getPendingChanges()
    configChanges.value = res.data || []
  } catch {
    configChanges.value = []
  }
}

async function onRefresh() {
  await loadData()
  refreshing.value = false
}

async function handleAddTemplate() {
  if (!newTemplateName.value.trim()) return
  try {
    await addTemplates({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      names: [newTemplateName.value.trim()],
    })
    showToast('模板已添加')
    newTemplateName.value = ''
    loadTemplates()
  } catch {
    // error handled by interceptor
  }
}

async function handleRemoveTemplate(templateId: number) {
  try {
    await showDialog({
      title: '删除模板',
      message: '确定要删除此模板吗？此操作需要投票通过。',
      showCancelButton: true,
    })
  } catch {
    return
  }

  try {
    await proposeChange({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      changeType: 'REMOVE_TEMPLATE',
      changeDetail: { templateId },
    })
    showToast('变更提议已提交，等待投票')
    loadConfigChanges()
  } catch {
    // error handled by interceptor
  }
}

function handleDeadlineConfirm({ selectedValues }: { selectedValues: string[] }) {
  const time = `${selectedValues[0].padStart(2, '0')}:${selectedValues[1].padStart(2, '0')}`
  pendingDeadline.value = time
  showDeadlinePicker.value = false

  proposeConfigChange('DEADLINE_TIME', { deadlineTime: time })
}

function handlePasswordChange() {
  showPasswordDialog.value = false
  proposeConfigChange('ROOM_PASSWORD', { password: tempPassword.value })
  tempPassword.value = ''
}

function handleAliasChange() {
  showAliasDialog.value = false
  proposeConfigChange('ROOM_ALIAS', { roomAlias: tempAlias.value })
  tempAlias.value = ''
}

async function proposeConfigChange(changeType: string, changeDetail: any) {
  try {
    await proposeChange({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      changeType,
      changeDetail,
    })
    showToast('变更提议已提交，等待投票')
    loadConfigChanges()
  } catch {
    // error handled by interceptor
  }
}

async function handleConfigVote(changeId: number, vote: string) {
  try {
    await voteConfigChange(changeId, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote,
    })
    showToast(vote === 'APPROVE' ? '已同意' : '已拒绝')
    configChanges.value = configChanges.value.filter(c => c.id !== changeId)
  } catch {
    // error handled by interceptor
  }
}

async function handleDismissRoom() {
  try {
    await showDialog({
      title: '解散房间',
      message: '此操作将永久删除房间及所有相关数据，确定要解散吗？',
      showCancelButton: true,
      confirmButtonText: '我已知晓',
      confirmButtonColor: '#ee0a24',
    })
  } catch {
    return
  }

  try {
    await showDialog({
      title: '二次确认',
      message: '解散后所有数据将无法恢复，确定继续吗？',
      showCancelButton: true,
      confirmButtonText: '确认解散',
      confirmButtonColor: '#ee0a24',
    })
  } catch {
    return
  }

  try {
    await dismissRoom(roomStore.roomCode, roomStore.userToken)
    roomStore.clearAuth()
    appStore.setUnreadCount(0)
    showToast('房间已解散')
    router.replace('/m/join')
  } catch {
    // error handled by interceptor
  }
}

function formatChangeDetail(detail: any): string {
  if (!detail) return ''
  try {
    return JSON.stringify(detail)
  } catch {
    return String(detail)
  }
}
</script>

<style scoped>
.room-config-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.add-tpl-wrapper {
  padding: 8px 16px;
}

.config-change-item {
  margin-bottom: 4px;
}

.cc-header {
  display: flex;
  align-items: center;
  gap: 8px;
}

.cc-body {
  margin-top: 4px;
  font-size: 13px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.cc-detail {
  color: var(--van-gray-6);
  font-size: 12px;
}

.cc-votes {
  color: var(--van-primary-color);
  font-size: 12px;
}

.cc-vote-buttons {
  display: flex;
  gap: 8px;
  padding: 8px 16px 12px;
  justify-content: flex-end;
}

.danger-zone {
  margin-top: 24px;
}

.section-title {
  font-size: 15px;
  font-weight: 600;
  padding: 16px 16px 8px;
}

.danger-title {
  color: #ee0a24;
}

.dialog-body {
  padding: 12px 16px;
}

.bottom-spacer {
  height: 40px;
}

.danger-zone :deep(.van-cell__title) {
  color: #ee0a24;
}
</style>
