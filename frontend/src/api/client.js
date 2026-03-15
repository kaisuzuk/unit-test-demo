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
  createProduct(token, body) {
    return request('/api/products', {
      method: 'POST',
      token,
      body,
    })
  },
  updateProduct(token, productId, body) {
    return request(`/api/products/${productId}`, {
      method: 'PUT',
      token,
      body,
    })
  },
  deleteProduct(token, productId) {
    return request(`/api/products/${productId}`, {
      method: 'DELETE',
      token,
    })
  },
  getWarehouses(token) {
    return request('/api/warehouses', { token })
  },
  createWarehouse(token, body) {
    return request('/api/warehouses', {
      method: 'POST',
      token,
      body,
    })
  },
  updateWarehouse(token, warehouseId, body) {
    return request(`/api/warehouses/${warehouseId}`, {
      method: 'PUT',
      token,
      body,
    })
  },
  deleteWarehouse(token, warehouseId) {
    return request(`/api/warehouses/${warehouseId}`, {
      method: 'DELETE',
      token,
    })
  },
  getSuppliers(token) {
    return request('/api/suppliers', { token })
  },
  createSupplier(token, body) {
    return request('/api/suppliers', {
      method: 'POST',
      token,
      body,
    })
  },
  updateSupplier(token, supplierId, body) {
    return request(`/api/suppliers/${supplierId}`, {
      method: 'PUT',
      token,
      body,
    })
  },
  deleteSupplier(token, supplierId) {
    return request(`/api/suppliers/${supplierId}`, {
      method: 'DELETE',
      token,
    })
  },
  getOrderReasons(token) {
    return request('/api/order-reasons', { token })
  },
  createOrderReason(token, body) {
    return request('/api/order-reasons', {
      method: 'POST',
      token,
      body,
    })
  },
  updateOrderReason(token, reasonId, body) {
    return request(`/api/order-reasons/${reasonId}`, {
      method: 'PUT',
      token,
      body,
    })
  },
  deleteOrderReason(token, reasonId) {
    return request(`/api/order-reasons/${reasonId}`, {
      method: 'DELETE',
      token,
    })
  },
  getInventoryAdjustmentReasons(token) {
    return request('/api/inventory-adjustment-reasons', { token })
  },
  createInventoryAdjustmentReason(token, body) {
    return request('/api/inventory-adjustment-reasons', {
      method: 'POST',
      token,
      body,
    })
  },
  updateInventoryAdjustmentReason(token, reasonId, body) {
    return request(`/api/inventory-adjustment-reasons/${reasonId}`, {
      method: 'PUT',
      token,
      body,
    })
  },
  deleteInventoryAdjustmentReason(token, reasonId) {
    return request(`/api/inventory-adjustment-reasons/${reasonId}`, {
      method: 'DELETE',
      token,
    })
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
