// Tab-local uncertainty hold. Never stores an invitation, contract identity, signer or OTP.
const HOLD_KEY = 'minicontract:customer-sign:unresolved'
export function createCustomerAttemptHold(getStorage) {
  let ownsAttempt = false
  const isHeld = () => { try { return getStorage().getItem(HOLD_KEY) !== null } catch { return true } }
  return {
    isHeld,
    begin() {
      if (isHeld()) return false
      try { getStorage().setItem(HOLD_KEY, 'pending'); ownsAttempt = getStorage().getItem(HOLD_KEY) === 'pending'; return ownsAttempt }
      catch { return false }
    },
    confirmExact() {
      if (!ownsAttempt) return false
      ownsAttempt = false
      try { getStorage().removeItem(HOLD_KEY); return !isHeld() } catch { return false }
    }
  }
}
const exactText = (v) => typeof v === 'string' && v.length > 0 && v.trim() === v
export function isExactAcceptedReceipt(response, vm) {
  const data = response?.data
  return response?.ok === true && ['Signed', 'Finished'].includes(data?.status) &&
    ['orgID', 'contractCode', 'partyCode'].every(k => exactText(vm?.[k]) && data[k] === vm[k])
}
// Waiting in the native model is either a draft or an order hold, not an available sign step.
export const canSubmitCustomerReceipt = status => status === 'Pending'
export function customerStatusCopy(status) {
  switch (status) {
    case 'Pending': return { tone: 'ready', title: 'Hồ sơ chờ ký', detail: 'Kiểm tra tài liệu trước khi xác nhận. Trạng thái này không chứng nhận chữ ký.' }
    case 'Waiting': return { tone: 'hold', title: 'Hồ sơ đang chờ', detail: 'Chưa đến lượt ký hoặc hồ sơ chưa sẵn sàng. Liên hệ người gửi nếu cần.' }
    case 'Signed': return { tone: 'recorded', title: 'Đã ghi nhận trạng thái ký', detail: 'Đây là trạng thái trả về của hồ sơ, không phải chứng nhận độc lập.' }
    case 'Finished': return { tone: 'recorded', title: 'Hồ sơ đã kết thúc', detail: 'Hệ thống ghi nhận hồ sơ đã hoàn tất hoặc kết thúc hiệu lực; không suy ra chữ ký của từng người.' }
    case 'Canceled': return { tone: 'hold', title: 'Hồ sơ đã hủy', detail: 'Không thể tiếp tục ký hồ sơ này.' }
    default: return { tone: 'hold', title: 'Chưa rõ trạng thái', detail: 'Chưa đủ thông tin để ký. Liên hệ người gửi hợp đồng.' }
  }
}
