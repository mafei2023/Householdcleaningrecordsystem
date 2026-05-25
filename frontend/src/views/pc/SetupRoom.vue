<template>
  <div class="setup-room-page" v-loading="pageLoading">
    <div class="page-header">
      <h2 class="page-title">
        <el-icon :size="24"><Setting /></el-icon>
        房间搭建
      </h2>
      <el-tag type="warning" size="large">BUILDING 阶段</el-tag>
    </div>

    <el-row :gutter="20">
      <!-- Left column -->
      <el-col :span="14">
        <!-- Basic settings -->
        <el-card class="setup-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><Tools /></el-icon>
              <span>基本设置</span>
            </div>
          </template>
          <el-form
            ref="basicFormRef"
            :model="basicForm"
            :rules="basicRules"
            label-width="120px"
            label-position="left"
          >
            <el-form-item label="房间别名" prop="roomAlias">
              <el-input v-model="basicForm.roomAlias" placeholder="给房间起个名字吧" maxlength="30" clearable />
            </el-form-item>

            <el-form-item label="打扫间隔" prop="cleanIntervalDays">
              <el-input-number
                v-model="basicForm.cleanIntervalDays"
                :min="1"
                :max="30"
                controls-position="right"
              />
              <span class="form-suffix">天</span>
            </el-form-item>

            <el-form-item label="颗粒度" prop="timeGranularity">
              <el-radio-group v-model="basicForm.timeGranularity">
                <el-radio value="DAILY">每天</el-radio>
                <el-radio value="PER_SCHEDULE">每次轮值</el-radio>
              </el-radio-group>
            </el-form-item>

            <el-form-item label="截止时间" prop="deadlineTime">
              <el-time-picker
                v-model="basicForm.deadlineTime"
                format="HH:mm"
                value-format="HH:mm"
                placeholder="选择截止时间"
              />
            </el-form-item>

            <el-form-item label="最大延期天数" prop="maxDeferDays">
              <el-input-number
                v-model="basicForm.maxDeferDays"
                :min="0"
                :max="14"
                controls-position="right"
              />
              <span class="form-suffix">天</span>
            </el-form-item>

            <el-form-item label="房间密码" prop="roomPassword">
              <el-input
                v-model="basicForm.roomPassword"
                placeholder="可选，留空则不设密码"
                type="password"
                show-password
                maxlength="20"
              />
            </el-form-item>
          </el-form>
        </el-card>

        <!-- Task templates -->
        <el-card class="setup-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><List /></el-icon>
              <span>打扫项目模板</span>
              <el-button type="primary" size="small" @click="addTemplate" style="margin-left: auto;">
                <el-icon><Plus /></el-icon>
                添加项目
              </el-button>
            </div>
          </template>
          <div class="template-list">
            <div
              v-for="(template, index) in templates"
              :key="index"
              class="template-row"
            >
              <span class="template-index">{{ index + 1 }}</span>
              <el-input
                v-model="templates[index]"
                :placeholder="`项目 ${index + 1}`"
                size="default"
                class="template-input"
              />
              <el-popconfirm
                title="确定要移除这个项目吗？"
                confirm-button-text="确定"
                cancel-button-text="取消"
                @confirm="removeTemplate(index)"
              >
                <template #reference>
                  <el-button type="danger" size="small" circle :disabled="templates.length <= 1">
                    <el-icon><Delete /></el-icon>
                  </el-button>
                </template>
              </el-popconfirm>
            </div>
          </div>
          <el-empty v-if="templates.length === 0" description="暂无打扫项目，请添加" :image-size="80" />
        </el-card>
      </el-col>

      <!-- Right column -->
      <el-col :span="10">
        <!-- Member list -->
        <el-card class="setup-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><UserFilled /></el-icon>
              <span>成员列表</span>
              <el-tag size="small" style="margin-left: 8px;">{{ memberCount }}</el-tag>
            </div>
          </template>
          <el-table :data="memberList" style="width: 100%" size="small" v-if="memberList.length > 0">
            <el-table-column prop="displayName" label="名称" min-width="100" />
            <el-table-column prop="joinOrder" label="序号" width="60" align="center" />
            <el-table-column label="角色" width="80" align="center">
              <template #default="{ $index }">
                <el-tag :type="$index === 0 ? 'danger' : 'info'" size="small">
                  {{ $index === 0 ? '创建者' : '成员' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="70" align="center" v-if="roomStore.isCreator">
              <template #default="{ row, $index }">
                <el-popconfirm
                  title="确定要踢出该成员吗？"
                  confirm-button-text="确定"
                  cancel-button-text="取消"
                  @confirm="handleKickMember(row.memberId)"
                  v-if="$index > 0"
                >
                  <template #reference>
                    <el-button type="danger" size="small" text>踢出</el-button>
                  </template>
                </el-popconfirm>
              </template>
            </el-table-column>
          </el-table>
          <el-empty v-else description="暂无成员加入" :image-size="60" />
        </el-card>

        <!-- Complete creation -->
        <el-card class="setup-card complete-card" shadow="hover">
          <template #header>
            <div class="card-header">
              <el-icon><CircleCheck /></el-icon>
              <span>完成创建</span>
            </div>
          </template>
          <div class="complete-info">
            <el-alert
              :title="memberCount < 2 ? `需要至少 2 名成员，当前 ${memberCount} 名` : `已满足条件：${memberCount} 名成员`"
              :type="memberCount < 2 ? 'warning' : 'success'"
              :closable="false"
              show-icon
            />
            <el-alert
              title="确认配置后将进入 ACTIVE 状态，届时部分设置将不可修改"
              type="info"
              :closable="false"
              show-icon
              class="complete-alert"
            />
            <el-button
              type="primary"
              size="large"
              :loading="completingLoading"
              :disabled="memberCount < 2"
              @click="handleCompleteCreation"
              class="complete-btn"
            >
              完成创建
            </el-button>
          </div>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormRules } from 'element-plus'
import {
  Setting, Tools, List, Plus, Delete, UserFilled, CircleCheck
} from '@element-plus/icons-vue'
import { getRoomInfo, setupRoom, completeCreation, kickMember } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import type { MemberInfo } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const pageLoading = ref(true)
const completingLoading = ref(false)
const memberCount = ref(0)
const memberList = ref<MemberInfo[]>([])

const basicFormRef = ref<FormInstance>()
const basicForm = reactive({
  roomAlias: '',
  cleanIntervalDays: 7,
  timeGranularity: 'DAILY',
  deadlineTime: '20:00',
  maxDeferDays: 3,
  roomPassword: ''
})

const basicRules: FormRules = {
  cleanIntervalDays: [
    { required: true, message: '请设置打扫间隔', trigger: 'blur' }
  ],
  deadlineTime: [
    { required: true, message: '请选择截止时间', trigger: 'change' }
  ]
}

const templates = ref<string[]>(['拖地', '擦桌子', '倒垃圾', '整理物品'])

function addTemplate() {
  templates.value.push('')
}

function removeTemplate(index: number) {
  templates.value.splice(index, 1)
}

async function loadRoomInfo() {
  pageLoading.value = true
  try {
    const res = await getRoomInfo(roomStore.roomCode)
    roomStore.setRoomInfo(res.data)
    memberCount.value = res.data.activeMemberCount
    // Load member list - using the room info we have
    // In production, there should be a dedicated API for member list
  } catch (err: any) {
    ElMessage.error(err.message || '加载房间信息失败')
  } finally {
    pageLoading.value = false
  }
}

async function handleSaveSettings() {
  if (!basicFormRef.value) return
  await basicFormRef.value.validate(async (valid) => {
    if (!valid) return
    try {
      await setupRoom({
        roomCode: roomStore.roomCode,
        userToken: roomStore.userToken,
        cleanIntervalDays: basicForm.cleanIntervalDays,
        timeGranularity: basicForm.timeGranularity,
        deadlineTime: basicForm.deadlineTime,
        maxDeferDays: basicForm.maxDeferDays,
        templates: templates.value.filter(t => t.trim()),
        roomPassword: basicForm.roomPassword || undefined,
        roomAlias: basicForm.roomAlias || undefined
      })
      ElMessage.success('设置已保存')
    } catch (err: any) {
      ElMessage.error(err.message || '保存设置失败')
    }
  })
}

async function handleCompleteCreation() {
  completingLoading.value = true
  try {
    // Save settings first
    await setupRoom({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      cleanIntervalDays: basicForm.cleanIntervalDays,
      timeGranularity: basicForm.timeGranularity,
      deadlineTime: basicForm.deadlineTime,
      maxDeferDays: basicForm.maxDeferDays,
      templates: templates.value.filter(t => t.trim()),
      roomPassword: basicForm.roomPassword || undefined,
      roomAlias: basicForm.roomAlias || undefined
    })
    // Then complete
    await completeCreation({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken
    })
    ElMessage.success('房间创建完成！')
    router.push('/pc/dashboard')
  } catch (err: any) {
    ElMessage.error(err.message || '创建失败')
  } finally {
    completingLoading.value = false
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
    await loadRoomInfo()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadRoomInfo()
})
</script>

<style scoped>
.setup-room-page {
  padding: 0;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}

.page-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 22px;
  color: #303133;
  margin: 0;
}

.setup-card {
  margin-bottom: 20px;
  border-radius: 8px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
  font-size: 15px;
}

.form-suffix {
  margin-left: 8px;
  color: #909399;
  font-size: 14px;
}

.template-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.template-row {
  display: flex;
  align-items: center;
  gap: 10px;
}

.template-index {
  width: 28px;
  height: 28px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: #ecf5ff;
  color: #409eff;
  border-radius: 50%;
  font-size: 13px;
  font-weight: 600;
  flex-shrink: 0;
}

.template-input {
  flex: 1;
}

.complete-info {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.complete-alert {
  margin: 0;
}

.complete-btn {
  width: 100%;
  margin-top: 4px;
}
</style>
