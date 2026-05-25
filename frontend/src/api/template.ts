import { get, post } from '@/utils/request'
import type { ApiResponse, TemplateResponse, AddTemplateRequest } from '@/types/api'

export function getTemplates(): Promise<ApiResponse<TemplateResponse[]>> {
  return get<TemplateResponse[]>('/template/list')
}

export function addTemplates(data: AddTemplateRequest): Promise<ApiResponse<void>> {
  return post<void>('/template/add', data)
}
