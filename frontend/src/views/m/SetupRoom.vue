<template>
  <div class="setup-room">
    <van-nav-bar title="创建房间" left-arrow @click-left="handleBack" />

    <van-overlay :show="loading" z-index="100">
      <div class="loading-wrapper">
        <van-loading type="spinner" size="32" color="#1989fa" />
        <span class="loading-text">保存中...</span>
      </div>
    </van-overlay>

    <template v-if="isAuthorized">
      <van-form @submit="handleComplete">
        <van-cell-group inset title="房间设置">
          <van-field
            v-model="form.roomAlias"
            label="房间名称"
            placeholder="可选，为房间取个名字"
            maxlength="30"
          />
          <van-field label="打扫周期(天)" center>
            <template #input>
              <van-stepper v-model="form.cleanIntervalDays" :min="1" :max="30" />
            </template>
          </van-field>
          <van-field label="时间粒度">
            <template #input>
              <van-radio-group v-model="form.timeGranularity" direction="horizontal">
                <van-radio name="DAY">按天</van-radio>
                <van-radio name="HALF_DAY">半天</van-radio>
              </van-radio-group>
            </template>
          </van-field>
          <van-field
            v-model="form.deadlineTime"
            label="截止时间"
            placeholder="请选择"
            readonly
            is-link
            @click="showTimePicker = true"
          />
          <van-field label="最大延期(天)" center>
            <template #input>
              <van-stepper v-model="form.maxDeferDays" :min="1" :max="365" />
            </template>
          </van-field>
          <van-field
            v-model="form.roomPassword"
            label="房间密码"
            placeholder="可选，设置加入密码"
            type="password"
            maxlength="20"
          />
        </van-cell-group>

        <van-cell-group inset title="固定模板">
          <div
            v-for="(tpl, index) in form.templates"
            :key="index"
            class="template-row"
          >
            <van-field
              v-model="form.templates[index]"
              :label="`模板${index + 1}`"
              :placeholder="`模板名称`"
              :rules="[{ required: true, message: '请输入模板名称' }]"
            >
              <template #button v-if="form.templates.length > 1">
                <van-button
                  size="small"
                  type="danger"
                  plain
                  icon="delete-o"
                  @click="removeTemplate(index)"
                />
              </template>
            </van-field>
          </div>
          <div class="add-tpl-btn">
            <van-button size="small" type="primary" plain icon="plus" @click="addTemplate">
              添加模板
            </van-button>
          </div>
        </van-cell-group>

        <van-cell-group v-if="members.length > 0" inset title="房间成员">
          <van-swipe-cell v-for="member in members" :key="member.memberId">
            <van-cell
              :title="member.displayName"
              :label="`加入顺序: ${member.joinOrder}`"
            />
            <template #right>
              <van-button
                square
                type="danger"
                text="移除"
                @click="handleKick(member.memberId)"
              />
            </template>
          </van-swipe-cell>
        </van-cell-group>

        <div class="submit-wrapper">
          <van-button
            round
            block
            type="primary"
            native-type="submit"
            :loading="submitting"
            :disabled="members.length < 2"
          >
            {{ members.length < 2 ? '至少需要2名成员' : '完成创建' }}
          </van-button>
        </div>
      </van-form>
    </template>

    <template v-else>
      <van-empty description="您无权访问此页面" />
    </template>

    <van-popup v-model:show="showTimePicker" position="bottom" round>
      <van-datetime-picker
        v-model="timePickerValue"
        type="time"
        title="选择截止时间"
        @confirm="handleTimeConfirm"
        @cancel="showTimePicker = false"
        :min-hour="0"
        :max-hour="23"
        :min-minute="0"
        :max-minute="59"
      />
    </van-popup>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { showToast, showDialog } from 'vant'
import { setupRoom, completeCreation, kickMember } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import type { MemberInfo } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const isAuthorized = computed(() =>
  roomStore.isCreator && roomStore.roomInfo?.status === 'BUILDING'
)

const loading = ref(false)
const submitting = ref(false)
const showTimePicker = ref(false)
const timePickerValue = ref(['23', '00'])
const members = ref<MemberInfo[]>([])

const form = reactive({
  roomAlias: '',
  cleanIntervalDays: 1,
  timeGranularity: 'DAY' as string,
  deadlineTime: '23:00',
  maxDeferDays: 30,
  roomPassword: '',
  templates: ['拖地', '擦桌子', '倒垃圾', '整理物品'] as string[],
})

onMounted(() => {
  if (!isAuthorized.value) return
  if (roomStore.roomCode) {
    members.value = roomStore.roomInfo?.activeMemberCount
      ? []
      : []
  }
})

function addTemplate() {
  form.templates.push('')
}

function removeTemplate(index: number) {
  form.templates.splice(index, 1)
}

function handleTimeConfirm({ selectedValues }: { selectedValues: string[] }) {
  form.deadlineTime = `${selectedValues[0].padStart(2, '0')}:${selectedValues[1].padStart(2, '0')}`
  showTimePicker.value = false
}

async function handleKick(targetMemberId: number) {
  try {
    await showDialog({
      title: '确认移除',
      message: '确定要移除此成员吗？',
      showCancelButton: true,
    })
  } catch {
    return
  }

  loading.value = true
  try {
    await kickMember({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      targetMemberId,
    })
    members.value = members.value.filter(m => m.memberId !== targetMemberId)
    showToast('已移除')
  } catch {
    // error handled by interceptor
  } finally {
    loading.value = false
  }
}

async function handleComplete() {
  const validTemplates = form.templates.filter(t => t.trim())
  if (validTemplates.length === 0) {
    showToast('请至少添加一个模板')
    return
  }

  submitting.value = true
  try {
    await setupRoom({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      cleanIntervalDays: form.cleanIntervalDays,
      timeGranularity: form.timeGranularity,
      deadlineTime: form.deadlineTime,
      maxDeferDays: form.maxDeferDays,
      templates: validTemplates.map(t => t.trim()),
      roomPassword: form.roomPassword || undefined,
      roomAlias: form.roomAlias || undefined,
    })

    await completeCreation({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
    })

    roomStore.roomInfo!.status = 'ACTIVE' as any
    showToast('房间创建成功')
    router.replace('/m/dashboard')
  } catch (e: any) {
    // error handled by interceptor
  } finally {
    submitting.value = false
  }
}

function handleBack() {
  showDialog({
    title: '退出创建',
    message: '退出后房间设置将不会保存，确定退出吗？',
    showCancelButton: true,
  }).then(() => {
    router.replace('/m/join')
  }).catch(() => {})
}
</script>

<style scoped>
.setup-room {
  min-height: 100vh;
  background: var(--van-background-2);
  padding-bottom: 40px;
}

.template-row {
  display: flex;
  align-items: center;
  background: var(--van-cell-background);
}

.template-row :deep(.van-field) {
  flex: 1;
}

.add-tpl-btn {
  padding: 12px 16px;
}

.submit-wrapper {
  margin: 24px 16px;
}

.loading-wrapper {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 100%;
}

.loading-text {
  margin-top: 12px;
  color: #fff;
  font-size: 14px;
}
</style>
