import { consola } from 'consola'
import { $api } from './useHttp' // 确保引入 $api
import type { ApiResult } from '~/types/auth' // 引入通用返回结构

export const useOssUpload = () => {

    // 1. 获取预签名 URL
    const getPresignedUrl = async (fileName: string): Promise<string> => {
        const res = await $api<ApiResult<{ uploadUrl: string }>>('/api/note/presigned-url', {
            query: { fileName }
        })

        if (!res.isSuccess) {
            throw new Error(res.message || '无法获取上传凭证')
        }

        return res.data.uploadUrl
    }

    // 2. 执行上传
    const uploadFile = async (file: File): Promise<string> => {
        try {
            consola.info(`[OSS] 开始上传: ${file.name}`)

            const uploadUrl = await getPresignedUrl(file.name)

            // 直传 MinIO
            const res = await fetch(uploadUrl, {
                method: 'PUT',
                body: file,
                headers: { 'Content-Type': file.type }
            })

            if (!res.ok) throw new Error(`MinIO 上传失败: ${res.statusText}`)

            // ▼▼▼ [核心修改] 提取 Key ▼▼▼
            // 上传 URL 格式: http://host:port/bucket-name/yyyy/MM/dd/guid.ext?...
            // 我们只需要 bucket-name 后面那部分: yyyy/MM/dd/guid.ext

            const urlObj = new URL(uploadUrl)
            const pathParts = urlObj.pathname.split('/')
            // pathParts[0] 是空字符串, [1] 是 bucket-name
            // 我们取 bucket-name 之后的所有部分组合起来
            const objectKey = pathParts.slice(2).join('/')

            if (!objectKey) throw new Error('无法提取文件 Key')

            consola.success(`[OSS] 上传成功，Key: ${objectKey}`)

            // 返回 Key (例如: 2026/01/09/abc-123.png)
            return objectKey

        } catch (e) {
            consola.error('[OSS] 上传流程异常', e)
            throw e
        }
    }

    return { uploadFile }
}