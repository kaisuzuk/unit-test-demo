const defaultHeaders = {
  'Content-Type': 'application/json',
}

async function request(path, { method = 'GET', body, token } = {}) {
  const response = await fetch(path, {
    method,
    headers: {
      ...defaultHeaders,
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  })

  if (!response.ok) {
    let message = `Request failed: ${response.status}`

    try {
      const payload = await response.json()
      if (payload?.error) {
        message = payload.error
      }
    } catch {
      // Ignore JSON parsing failures for non-JSON error bodies.
    }

    throw new Error(message)
  }

  if (response.status === 204) {
    return null
  }

  return response.json()
}

export const apiClient = {
  requestOtp(email) {
    return request('/api/auth/request-otp', {
      method: 'POST',
      body: { email },
    })
  },
  verifyOtp(email, code) {
    return request('/api/auth/verify-otp', {
      method: 'POST',
      body: { email, code },
    })
  },
  getProducts(token) {
    return request('/api/products', { token })
  },
  getWarehouses(token) {
    return request('/api/warehouses', { token })
  },
  getSuppliers(token) {
    return request('/api/suppliers', { token })
  },
  getOrderReasons(token) {
    return request('/api/order-reasons', { token })
  },
  getInventoryAdjustmentReasons(token) {
    return request('/api/inventory-adjustment-reasons', { token })
  },
  getOrders(token) {
    return request('/api/orders', { token })
  },
  createOrder(token, body) {
    return request('/api/orders', {
      method: 'POST',
      token,
      body,
    })
  },
  getInventoryAdjustments(token) {
    return request('/api/inventory-adjustments', { token })
  },
  createInventoryAdjustment(token, body) {
    return request('/api/inventory-adjustments', {
      method: 'POST',
      token,
      body,
    })
  },
}
