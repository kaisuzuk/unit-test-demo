<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { apiClient } from './api/client'

const storageKey = 'unit-test-demo-session'

const navigationItems = [
  { key: 'overview', title: 'Overview', icon: 'mdi-view-dashboard-outline' },
  { key: 'products', title: 'Products', icon: 'mdi-package-variant-closed' },
  { key: 'warehouses', title: 'Warehouses', icon: 'mdi-warehouse' },
  { key: 'suppliers', title: 'Suppliers', icon: 'mdi-truck-delivery-outline' },
  { key: 'orderReasons', title: 'Order Reasons', icon: 'mdi-format-list-bulleted-square' },
  { key: 'inventoryReasons', title: 'Inventory Reasons', icon: 'mdi-clipboard-list-outline' },
  { key: 'orders', title: 'Orders', icon: 'mdi-file-document-edit-outline' },
  { key: 'adjustments', title: 'Adjustments', icon: 'mdi-swap-vertical-bold' },
]

const adjustmentTypeOptions = ['INCREASE', 'DECREASE']

const activeView = ref('overview')
const drawer = ref(true)
const loading = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

const session = reactive({
  token: '',
  email: '',
  accountId: '',
  userId: '',
  expiresAtUtc: '',
})

const otpRequest = reactive({
  email: '',
  devOtpCode: '',
  expiresAtUtc: '',
  otpRequestId: '',
})

const verifyForm = reactive({
  email: '',
  code: '',
})

const products = ref([])
const warehouses = ref([])
const suppliers = ref([])
const orderReasons = ref([])
const inventoryReasons = ref([])
const orders = ref([])
const adjustments = ref([])

const orderForm = reactive({
  supplierId: '',
  warehouseId: '',
  reasonId: '',
  notes: '',
  lines: [{ productId: '', quantity: 1 }],
})

const adjustmentForm = reactive({
  productId: '',
  warehouseId: '',
  reasonId: '',
  quantity: 1,
  unitCost: 0,
  referenceNumber: '',
  notes: '',
})

const productDialog = reactive({
  open: false,
  isEdit: false,
  form: {
    productId: '',
    productCode: '',
    productName: '',
    supplierId: '',
    unitPrice: 0,
    isActive: true,
  },
})

const warehouseDialog = reactive({
  open: false,
  isEdit: false,
  form: {
    warehouseId: '',
    warehouseCode: '',
    warehouseName: '',
    address: '',
    isActive: true,
  },
})

const supplierDialog = reactive({
  open: false,
  isEdit: false,
  form: {
    supplierId: '',
    supplierCode: '',
    supplierName: '',
    contactName: '',
    phoneNumber: '',
  },
})

const orderReasonDialog = reactive({
  open: false,
  isEdit: false,
  form: {
    reasonId: '',
    reasonCode: '',
    reasonName: '',
    sortOrder: 1,
  },
})

const inventoryReasonDialog = reactive({
  open: false,
  isEdit: false,
  form: {
    reasonId: '',
    reasonCode: '',
    reasonName: '',
    adjustmentType: 'INCREASE',
    sortOrder: 1,
  },
})

const isAuthenticated = computed(() => session.token.length > 0)

const filteredProductsForOrder = computed(() => {
  if (!orderForm.supplierId) {
    return products.value
  }

  return products.value.filter((product) => product.supplierId === orderForm.supplierId)
})

const dashboardStats = computed(() => [
  { label: 'Products', value: products.value.length, icon: 'mdi-package-variant-closed' },
  { label: 'Warehouses', value: warehouses.value.length, icon: 'mdi-warehouse' },
  { label: 'Suppliers', value: suppliers.value.length, icon: 'mdi-truck-delivery-outline' },
  { label: 'Orders', value: orders.value.length, icon: 'mdi-file-document-outline' },
])

function saveSession() {
  localStorage.setItem(storageKey, JSON.stringify({ ...session }))
}

function clearMessages() {
  errorMessage.value = ''
  successMessage.value = ''
}

function setError(error) {
  errorMessage.value = error instanceof Error ? error.message : String(error)
}

function setSuccess(message) {
  successMessage.value = message
}

function restoreSession() {
  const raw = localStorage.getItem(storageKey)
  if (!raw) {
    return
  }

  try {
    const parsed = JSON.parse(raw)
    session.token = parsed.token ?? ''
    session.email = parsed.email ?? ''
    session.accountId = parsed.accountId ?? ''
    session.userId = parsed.userId ?? ''
    session.expiresAtUtc = parsed.expiresAtUtc ?? ''
  } catch {
    localStorage.removeItem(storageKey)
  }
}

function logout() {
  session.token = ''
  session.email = ''
  session.accountId = ''
  session.userId = ''
  session.expiresAtUtc = ''
  localStorage.removeItem(storageKey)
  activeView.value = 'overview'
  clearMessages()
}

async function withLoading(work) {
  clearMessages()
  loading.value = true
  try {
    await work()
  } catch (error) {
    setError(error)
  } finally {
    loading.value = false
  }
}

async function loadAllData() {
  if (!session.token) {
    return
  }

  const [
    productsResponse,
    warehousesResponse,
    suppliersResponse,
    orderReasonsResponse,
    inventoryReasonsResponse,
    ordersResponse,
    adjustmentsResponse,
  ] = await Promise.all([
    apiClient.getProducts(session.token),
    apiClient.getWarehouses(session.token),
    apiClient.getSuppliers(session.token),
    apiClient.getOrderReasons(session.token),
    apiClient.getInventoryAdjustmentReasons(session.token),
    apiClient.getOrders(session.token),
    apiClient.getInventoryAdjustments(session.token),
  ])

  products.value = productsResponse
  warehouses.value = warehousesResponse
  suppliers.value = suppliersResponse
  orderReasons.value = orderReasonsResponse
  inventoryReasons.value = inventoryReasonsResponse
  orders.value = ordersResponse
  adjustments.value = adjustmentsResponse
}

async function handleRequestOtp() {
  await withLoading(async () => {
    const response = await apiClient.requestOtp(otpRequest.email)
    otpRequest.devOtpCode = response.devOtpCode
    otpRequest.expiresAtUtc = response.expiresAtUtc
    otpRequest.otpRequestId = response.otpRequestId
    verifyForm.email = response.email
    verifyForm.code = response.devOtpCode
    setSuccess('OTP を発行しました。開発用コードを確認欄へ反映しています。')
  })
}

async function handleVerifyOtp() {
  await withLoading(async () => {
    const response = await apiClient.verifyOtp(verifyForm.email, verifyForm.code)
    session.token = response.accessToken
    session.email = response.email
    session.accountId = response.accountId
    session.userId = response.userId
    session.expiresAtUtc = response.expiresAtUtc
    saveSession()
    await loadAllData()
    setSuccess('ログインに成功しました。')
  })
}

function resetOrderForm() {
  orderForm.supplierId = ''
  orderForm.warehouseId = ''
  orderForm.reasonId = ''
  orderForm.notes = ''
  orderForm.lines = [{ productId: '', quantity: 1 }]
}

function resetAdjustmentForm() {
  adjustmentForm.productId = ''
  adjustmentForm.warehouseId = ''
  adjustmentForm.reasonId = ''
  adjustmentForm.quantity = 1
  adjustmentForm.unitCost = 0
  adjustmentForm.referenceNumber = ''
  adjustmentForm.notes = ''
}

function addOrderLine() {
  orderForm.lines.push({ productId: '', quantity: 1 })
}

function removeOrderLine(index) {
  if (orderForm.lines.length === 1) {
    orderForm.lines[0] = { productId: '', quantity: 1 }
    return
  }

  orderForm.lines.splice(index, 1)
}

async function refreshAll() {
  await withLoading(async () => {
    await loadAllData()
    setSuccess('最新データを取得しました。')
  })
}

async function submitOrder() {
  await withLoading(async () => {
    const payload = {
      supplierId: orderForm.supplierId,
      warehouseId: orderForm.warehouseId,
      reasonId: orderForm.reasonId,
      notes: orderForm.notes,
      lines: orderForm.lines.map((line) => ({
        productId: line.productId,
        quantity: Number(line.quantity),
      })),
    }

    await apiClient.createOrder(session.token, payload)
    await loadAllData()
    resetOrderForm()
    setSuccess('発注を登録しました。')
  })
}

async function submitAdjustment() {
  await withLoading(async () => {
    const payload = {
      productId: adjustmentForm.productId,
      warehouseId: adjustmentForm.warehouseId,
      reasonId: adjustmentForm.reasonId,
      quantity: Number(adjustmentForm.quantity),
      unitCost: Number(adjustmentForm.unitCost),
      referenceNumber: adjustmentForm.referenceNumber,
      notes: adjustmentForm.notes,
    }

    await apiClient.createInventoryAdjustment(session.token, payload)
    await loadAllData()
    resetAdjustmentForm()
    setSuccess('在庫調整を登録しました。')
  })
}

function openProductDialog(product = null) {
  productDialog.isEdit = Boolean(product)
  productDialog.form.productId = product?.productId ?? ''
  productDialog.form.productCode = product?.productCode ?? ''
  productDialog.form.productName = product?.productName ?? ''
  productDialog.form.supplierId = product?.supplierId ?? ''
  productDialog.form.unitPrice = product?.unitPrice ?? 0
  productDialog.form.isActive = product?.isActive ?? true
  productDialog.open = true
}

async function saveProduct() {
  await withLoading(async () => {
    const payload = {
      productCode: productDialog.form.productCode,
      productName: productDialog.form.productName,
      supplierId: productDialog.form.supplierId,
      unitPrice: Number(productDialog.form.unitPrice),
      isActive: productDialog.form.isActive,
    }

    if (productDialog.isEdit) {
      await apiClient.updateProduct(session.token, productDialog.form.productId, payload)
      setSuccess('商品を更新しました。')
    } else {
      await apiClient.createProduct(session.token, payload)
      setSuccess('商品を登録しました。')
    }

    productDialog.open = false
    await loadAllData()
  })
}

async function deleteProduct(product) {
  if (!window.confirm(`商品 ${product.productCode} を削除しますか？`)) {
    return
  }

  await withLoading(async () => {
    await apiClient.deleteProduct(session.token, product.productId)
    await loadAllData()
    setSuccess('商品を削除しました。')
  })
}

function openWarehouseDialog(warehouse = null) {
  warehouseDialog.isEdit = Boolean(warehouse)
  warehouseDialog.form.warehouseId = warehouse?.warehouseId ?? ''
  warehouseDialog.form.warehouseCode = warehouse?.warehouseCode ?? ''
  warehouseDialog.form.warehouseName = warehouse?.warehouseName ?? ''
  warehouseDialog.form.address = warehouse?.address ?? ''
  warehouseDialog.form.isActive = warehouse?.isActive ?? true
  warehouseDialog.open = true
}

async function saveWarehouse() {
  await withLoading(async () => {
    const payload = {
      warehouseCode: warehouseDialog.form.warehouseCode,
      warehouseName: warehouseDialog.form.warehouseName,
      address: warehouseDialog.form.address,
      isActive: warehouseDialog.form.isActive,
    }

    if (warehouseDialog.isEdit) {
      await apiClient.updateWarehouse(session.token, warehouseDialog.form.warehouseId, payload)
      setSuccess('倉庫を更新しました。')
    } else {
      await apiClient.createWarehouse(session.token, payload)
      setSuccess('倉庫を登録しました。')
    }

    warehouseDialog.open = false
    await loadAllData()
  })
}

async function deleteWarehouse(warehouse) {
  if (!window.confirm(`倉庫 ${warehouse.warehouseCode} を削除しますか？`)) {
    return
  }

  await withLoading(async () => {
    await apiClient.deleteWarehouse(session.token, warehouse.warehouseId)
    await loadAllData()
    setSuccess('倉庫を削除しました。')
  })
}

function openSupplierDialog(supplier = null) {
  supplierDialog.isEdit = Boolean(supplier)
  supplierDialog.form.supplierId = supplier?.supplierId ?? ''
  supplierDialog.form.supplierCode = supplier?.supplierCode ?? ''
  supplierDialog.form.supplierName = supplier?.supplierName ?? ''
  supplierDialog.form.contactName = supplier?.contactName ?? ''
  supplierDialog.form.phoneNumber = supplier?.phoneNumber ?? ''
  supplierDialog.open = true
}

async function saveSupplier() {
  await withLoading(async () => {
    const payload = {
      supplierCode: supplierDialog.form.supplierCode,
      supplierName: supplierDialog.form.supplierName,
      contactName: supplierDialog.form.contactName,
      phoneNumber: supplierDialog.form.phoneNumber,
    }

    if (supplierDialog.isEdit) {
      await apiClient.updateSupplier(session.token, supplierDialog.form.supplierId, payload)
      setSuccess('仕入先を更新しました。')
    } else {
      await apiClient.createSupplier(session.token, payload)
      setSuccess('仕入先を登録しました。')
    }

    supplierDialog.open = false
    await loadAllData()
  })
}

async function deleteSupplier(supplier) {
  if (!window.confirm(`仕入先 ${supplier.supplierCode} を削除しますか？`)) {
    return
  }

  await withLoading(async () => {
    await apiClient.deleteSupplier(session.token, supplier.supplierId)
    await loadAllData()
    setSuccess('仕入先を削除しました。')
  })
}

function openOrderReasonDialog(reason = null) {
  orderReasonDialog.isEdit = Boolean(reason)
  orderReasonDialog.form.reasonId = reason?.reasonId ?? ''
  orderReasonDialog.form.reasonCode = reason?.reasonCode ?? ''
  orderReasonDialog.form.reasonName = reason?.reasonName ?? ''
  orderReasonDialog.form.sortOrder = reason?.sortOrder ?? 1
  orderReasonDialog.open = true
}

async function saveOrderReason() {
  await withLoading(async () => {
    const payload = {
      reasonCode: orderReasonDialog.form.reasonCode,
      reasonName: orderReasonDialog.form.reasonName,
      sortOrder: Number(orderReasonDialog.form.sortOrder),
    }

    if (orderReasonDialog.isEdit) {
      await apiClient.updateOrderReason(session.token, orderReasonDialog.form.reasonId, payload)
      setSuccess('発注理由を更新しました。')
    } else {
      await apiClient.createOrderReason(session.token, payload)
      setSuccess('発注理由を登録しました。')
    }

    orderReasonDialog.open = false
    await loadAllData()
  })
}

async function deleteOrderReason(reason) {
  if (!window.confirm(`発注理由 ${reason.reasonCode} を削除しますか？`)) {
    return
  }

  await withLoading(async () => {
    await apiClient.deleteOrderReason(session.token, reason.reasonId)
    await loadAllData()
    setSuccess('発注理由を削除しました。')
  })
}

function openInventoryReasonDialog(reason = null) {
  inventoryReasonDialog.isEdit = Boolean(reason)
  inventoryReasonDialog.form.reasonId = reason?.reasonId ?? ''
  inventoryReasonDialog.form.reasonCode = reason?.reasonCode ?? ''
  inventoryReasonDialog.form.reasonName = reason?.reasonName ?? ''
  inventoryReasonDialog.form.adjustmentType = reason?.adjustmentType ?? 'INCREASE'
  inventoryReasonDialog.form.sortOrder = reason?.sortOrder ?? 1
  inventoryReasonDialog.open = true
}

async function saveInventoryReason() {
  await withLoading(async () => {
    const payload = {
      reasonCode: inventoryReasonDialog.form.reasonCode,
      reasonName: inventoryReasonDialog.form.reasonName,
      adjustmentType: inventoryReasonDialog.form.adjustmentType,
      sortOrder: Number(inventoryReasonDialog.form.sortOrder),
    }

    if (inventoryReasonDialog.isEdit) {
      await apiClient.updateInventoryAdjustmentReason(session.token, inventoryReasonDialog.form.reasonId, payload)
      setSuccess('在庫調整理由を更新しました。')
    } else {
      await apiClient.createInventoryAdjustmentReason(session.token, payload)
      setSuccess('在庫調整理由を登録しました。')
    }

    inventoryReasonDialog.open = false
    await loadAllData()
  })
}

async function deleteInventoryReason(reason) {
  if (!window.confirm(`在庫調整理由 ${reason.reasonCode} を削除しますか？`)) {
    return
  }

  await withLoading(async () => {
    await apiClient.deleteInventoryAdjustmentReason(session.token, reason.reasonId)
    await loadAllData()
    setSuccess('在庫調整理由を削除しました。')
  })
}

function formatDate(value) {
  if (!value) {
    return '-'
  }

  return new Intl.DateTimeFormat('ja-JP', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value))
}

function formatCurrency(value) {
  return new Intl.NumberFormat('ja-JP', {
    style: 'currency',
    currency: 'JPY',
    maximumFractionDigits: 2,
  }).format(Number(value ?? 0))
}

onMounted(async () => {
  restoreSession()

  if (session.token) {
    await withLoading(async () => {
      await loadAllData()
    })
  }
})
</script>

<template>
  <v-app>
    <template v-if="!isAuthenticated">
      <v-main class="bg-background">
        <v-container class="py-10">
          <v-row justify="center">
            <v-col cols="12" md="10" lg="8">
              <v-card class="rounded-xl">
                <v-card-title class="text-h4 font-weight-bold pt-8 px-8">
                  UnitTestDemo Frontend
                </v-card-title>
                <v-card-subtitle class="px-8 pb-6 text-body-1">
                  Vue 3 + Vuetify でバックエンド API を操作する確認用フロントエンドです。
                </v-card-subtitle>
                <v-divider />
                <v-card-text class="pa-8">
                  <v-alert v-if="errorMessage" type="error" variant="tonal" class="mb-4">
                    {{ errorMessage }}
                  </v-alert>
                  <v-alert v-if="successMessage" type="success" variant="tonal" class="mb-4">
                    {{ successMessage }}
                  </v-alert>

                  <v-row>
                    <v-col cols="12" md="6">
                      <v-card variant="outlined" class="h-100">
                        <v-card-title>1. OTP 発行</v-card-title>
                        <v-card-text>
                          <v-text-field
                            v-model="otpRequest.email"
                            label="Email"
                            placeholder="buyer@demo.local"
                            prepend-inner-icon="mdi-email-outline"
                          />
                          <v-btn color="primary" block :loading="loading" @click="handleRequestOtp">
                            Request OTP
                          </v-btn>
                        </v-card-text>
                      </v-card>
                    </v-col>

                    <v-col cols="12" md="6">
                      <v-card variant="outlined" class="h-100">
                        <v-card-title>2. OTP 検証</v-card-title>
                        <v-card-text>
                          <v-text-field
                            v-model="verifyForm.email"
                            label="Email"
                            prepend-inner-icon="mdi-account-outline"
                          />
                          <v-text-field
                            v-model="verifyForm.code"
                            label="OTP Code"
                            prepend-inner-icon="mdi-shield-key-outline"
                          />
                          <v-sheet color="grey-lighten-4" rounded="lg" class="pa-4 mb-4">
                            <div class="text-subtitle-2">開発用 OTP 情報</div>
                            <div class="text-body-2">OTP Request ID: {{ otpRequest.otpRequestId || '-' }}</div>
                            <div class="text-body-2">Dev OTP: {{ otpRequest.devOtpCode || '-' }}</div>
                            <div class="text-body-2">Expires: {{ formatDate(otpRequest.expiresAtUtc) }}</div>
                          </v-sheet>
                          <v-btn color="primary" block :loading="loading" @click="handleVerifyOtp">
                            Verify OTP
                          </v-btn>
                        </v-card-text>
                      </v-card>
                    </v-col>
                  </v-row>
                </v-card-text>
              </v-card>
            </v-col>
          </v-row>
        </v-container>
      </v-main>
    </template>

    <template v-else>
      <v-navigation-drawer v-model="drawer" width="280">
        <v-list-item
          title="UnitTestDemo"
          subtitle="Retail Inventory"
          prepend-icon="mdi-storefront-outline"
          class="py-4"
        />
        <v-divider />
        <v-list nav density="comfortable">
          <v-list-item
            v-for="item in navigationItems"
            :key="item.key"
            :prepend-icon="item.icon"
            :title="item.title"
            :active="activeView === item.key"
            @click="activeView = item.key"
          />
        </v-list>
      </v-navigation-drawer>

      <v-app-bar flat color="surface">
        <v-app-bar-nav-icon @click="drawer = !drawer" />
        <v-app-bar-title>API Operations Console</v-app-bar-title>
        <template #append>
          <v-btn variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="refreshAll">
            Refresh
          </v-btn>
          <v-btn variant="text" prepend-icon="mdi-logout" @click="logout">
            Logout
          </v-btn>
        </template>
      </v-app-bar>

      <v-main class="bg-background">
        <v-container fluid class="pa-6">
          <v-alert v-if="errorMessage" type="error" variant="tonal" class="mb-4">
            {{ errorMessage }}
          </v-alert>
          <v-alert v-if="successMessage" type="success" variant="tonal" class="mb-4">
            {{ successMessage }}
          </v-alert>

          <template v-if="activeView === 'overview'">
            <v-row class="mb-4">
              <v-col v-for="stat in dashboardStats" :key="stat.label" cols="12" sm="6" lg="3">
                <v-card rounded="xl">
                  <v-card-text class="d-flex align-center justify-space-between">
                    <div>
                      <div class="text-overline">{{ stat.label }}</div>
                      <div class="text-h4 font-weight-bold">{{ stat.value }}</div>
                    </div>
                    <v-icon :icon="stat.icon" size="40" color="primary" />
                  </v-card-text>
                </v-card>
              </v-col>
            </v-row>

            <v-card rounded="xl">
              <v-card-title>Session</v-card-title>
              <v-card-text>
                <v-row>
                  <v-col cols="12" md="6">
                    <div class="text-caption text-medium-emphasis">Email</div>
                    <div class="text-body-1 mb-4">{{ session.email }}</div>
                    <div class="text-caption text-medium-emphasis">Account ID</div>
                    <div class="text-body-1 mb-4">{{ session.accountId }}</div>
                  </v-col>
                  <v-col cols="12" md="6">
                    <div class="text-caption text-medium-emphasis">User ID</div>
                    <div class="text-body-1 mb-4">{{ session.userId }}</div>
                    <div class="text-caption text-medium-emphasis">Token Expires</div>
                    <div class="text-body-1">{{ formatDate(session.expiresAtUtc) }}</div>
                  </v-col>
                </v-row>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'products'">
            <v-card rounded="xl">
              <v-card-title class="d-flex justify-space-between align-center">
                <span>Products</span>
                <v-btn color="primary" prepend-icon="mdi-plus" @click="openProductDialog()">
                  Create
                </v-btn>
              </v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Supplier</th>
                      <th>Unit Price</th>
                      <th>Status</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="product in products" :key="product.productId">
                      <td>{{ product.productCode }}</td>
                      <td>{{ product.productName }}</td>
                      <td>{{ product.supplierName }}</td>
                      <td>{{ formatCurrency(product.unitPrice) }}</td>
                      <td>
                        <v-chip :color="product.isActive ? 'success' : 'error'" size="small">
                          {{ product.isActive ? 'Active' : 'Inactive' }}
                        </v-chip>
                      </td>
                      <td>
                        <v-btn size="small" variant="text" @click="openProductDialog(product)">Edit</v-btn>
                        <v-btn size="small" variant="text" color="error" @click="deleteProduct(product)">Delete</v-btn>
                      </td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'warehouses'">
            <v-card rounded="xl">
              <v-card-title class="d-flex justify-space-between align-center">
                <span>Warehouses</span>
                <v-btn color="primary" prepend-icon="mdi-plus" @click="openWarehouseDialog()">
                  Create
                </v-btn>
              </v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Address</th>
                      <th>Status</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="warehouse in warehouses" :key="warehouse.warehouseId">
                      <td>{{ warehouse.warehouseCode }}</td>
                      <td>{{ warehouse.warehouseName }}</td>
                      <td>{{ warehouse.address }}</td>
                      <td>
                        <v-chip :color="warehouse.isActive ? 'success' : 'error'" size="small">
                          {{ warehouse.isActive ? 'Active' : 'Inactive' }}
                        </v-chip>
                      </td>
                      <td>
                        <v-btn size="small" variant="text" @click="openWarehouseDialog(warehouse)">Edit</v-btn>
                        <v-btn size="small" variant="text" color="error" @click="deleteWarehouse(warehouse)">Delete</v-btn>
                      </td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'suppliers'">
            <v-card rounded="xl">
              <v-card-title class="d-flex justify-space-between align-center">
                <span>Suppliers</span>
                <v-btn color="primary" prepend-icon="mdi-plus" @click="openSupplierDialog()">
                  Create
                </v-btn>
              </v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Contact</th>
                      <th>Phone</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="supplier in suppliers" :key="supplier.supplierId">
                      <td>{{ supplier.supplierCode }}</td>
                      <td>{{ supplier.supplierName }}</td>
                      <td>{{ supplier.contactName }}</td>
                      <td>{{ supplier.phoneNumber }}</td>
                      <td>
                        <v-btn size="small" variant="text" @click="openSupplierDialog(supplier)">Edit</v-btn>
                        <v-btn size="small" variant="text" color="error" @click="deleteSupplier(supplier)">Delete</v-btn>
                      </td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'orderReasons'">
            <v-card rounded="xl">
              <v-card-title class="d-flex justify-space-between align-center">
                <span>Order Reasons</span>
                <v-btn color="primary" prepend-icon="mdi-plus" @click="openOrderReasonDialog()">
                  Create
                </v-btn>
              </v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Sort</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="reason in orderReasons" :key="reason.reasonId">
                      <td>{{ reason.reasonCode }}</td>
                      <td>{{ reason.reasonName }}</td>
                      <td>{{ reason.sortOrder }}</td>
                      <td>
                        <v-btn size="small" variant="text" @click="openOrderReasonDialog(reason)">Edit</v-btn>
                        <v-btn size="small" variant="text" color="error" @click="deleteOrderReason(reason)">Delete</v-btn>
                      </td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'inventoryReasons'">
            <v-card rounded="xl">
              <v-card-title class="d-flex justify-space-between align-center">
                <span>Inventory Adjustment Reasons</span>
                <v-btn color="primary" prepend-icon="mdi-plus" @click="openInventoryReasonDialog()">
                  Create
                </v-btn>
              </v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Type</th>
                      <th>Sort</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="reason in inventoryReasons" :key="reason.reasonId">
                      <td>{{ reason.reasonCode }}</td>
                      <td>{{ reason.reasonName }}</td>
                      <td>{{ reason.adjustmentType }}</td>
                      <td>{{ reason.sortOrder }}</td>
                      <td>
                        <v-btn size="small" variant="text" @click="openInventoryReasonDialog(reason)">Edit</v-btn>
                        <v-btn size="small" variant="text" color="error" @click="deleteInventoryReason(reason)">Delete</v-btn>
                      </td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'orders'">
            <v-row>
              <v-col cols="12" lg="5">
                <v-card rounded="xl">
                  <v-card-title>Create Order</v-card-title>
                  <v-card-text>
                    <v-select
                      v-model="orderForm.supplierId"
                      :items="suppliers"
                      item-title="supplierName"
                      item-value="supplierId"
                      label="Supplier"
                    />
                    <v-select
                      v-model="orderForm.warehouseId"
                      :items="warehouses"
                      item-title="warehouseName"
                      item-value="warehouseId"
                      label="Warehouse"
                    />
                    <v-select
                      v-model="orderForm.reasonId"
                      :items="orderReasons"
                      item-title="reasonName"
                      item-value="reasonId"
                      label="Order Reason"
                    />
                    <v-textarea v-model="orderForm.notes" label="Notes" rows="3" />

                    <v-divider class="my-4" />
                    <div class="d-flex align-center justify-space-between mb-3">
                      <div class="text-subtitle-1 font-weight-medium">Lines</div>
                      <v-btn size="small" variant="outlined" prepend-icon="mdi-plus" @click="addOrderLine">
                        Add Line
                      </v-btn>
                    </div>

                    <v-sheet
                      v-for="(line, index) in orderForm.lines"
                      :key="index"
                      rounded="lg"
                      color="grey-lighten-4"
                      class="pa-3 mb-3"
                    >
                      <v-select
                        v-model="line.productId"
                        :items="filteredProductsForOrder"
                        item-title="productName"
                        item-value="productId"
                        label="Product"
                      />
                      <v-text-field
                        v-model.number="line.quantity"
                        label="Quantity"
                        type="number"
                        min="1"
                      />
                      <div class="d-flex justify-end">
                        <v-btn
                          size="small"
                          variant="text"
                          color="error"
                          prepend-icon="mdi-delete-outline"
                          @click="removeOrderLine(index)"
                        >
                          Remove
                        </v-btn>
                      </div>
                    </v-sheet>

                    <v-btn color="primary" block :loading="loading" @click="submitOrder">
                      Submit Order
                    </v-btn>
                  </v-card-text>
                </v-card>
              </v-col>

              <v-col cols="12" lg="7">
                <v-card rounded="xl">
                  <v-card-title>Orders</v-card-title>
                  <v-card-text>
                    <v-expansion-panels variant="accordion">
                      <v-expansion-panel v-for="order in orders" :key="order.orderId">
                        <v-expansion-panel-title>
                          <div class="d-flex flex-column">
                            <div class="text-subtitle-1">{{ order.orderNumber }} / {{ order.supplierName }}</div>
                            <div class="text-caption text-medium-emphasis">
                              {{ formatDate(order.orderedAtUtc) }} / {{ formatCurrency(order.totalAmount) }}
                            </div>
                          </div>
                        </v-expansion-panel-title>
                        <v-expansion-panel-text>
                          <div class="mb-3">Warehouse: {{ order.warehouseName }}</div>
                          <div class="mb-3">Reason: {{ order.reasonName }}</div>
                          <div class="mb-3">Notes: {{ order.notes || '-' }}</div>
                          <v-table density="compact">
                            <thead>
                              <tr>
                                <th>Product</th>
                                <th>Qty</th>
                                <th>Unit Price</th>
                                <th>Line Total</th>
                              </tr>
                            </thead>
                            <tbody>
                              <tr v-for="line in order.lines" :key="`${order.orderId}-${line.productId}`">
                                <td>{{ line.productCode }} / {{ line.productName }}</td>
                                <td>{{ line.quantity }}</td>
                                <td>{{ formatCurrency(line.unitPrice) }}</td>
                                <td>{{ formatCurrency(line.lineTotal) }}</td>
                              </tr>
                            </tbody>
                          </v-table>
                        </v-expansion-panel-text>
                      </v-expansion-panel>
                    </v-expansion-panels>
                  </v-card-text>
                </v-card>
              </v-col>
            </v-row>
          </template>

          <template v-else-if="activeView === 'adjustments'">
            <v-row>
              <v-col cols="12" lg="5">
                <v-card rounded="xl">
                  <v-card-title>Create Inventory Adjustment</v-card-title>
                  <v-card-text>
                    <v-select
                      v-model="adjustmentForm.productId"
                      :items="products"
                      item-title="productName"
                      item-value="productId"
                      label="Product"
                    />
                    <v-select
                      v-model="adjustmentForm.warehouseId"
                      :items="warehouses"
                      item-title="warehouseName"
                      item-value="warehouseId"
                      label="Warehouse"
                    />
                    <v-select
                      v-model="adjustmentForm.reasonId"
                      :items="inventoryReasons"
                      item-title="reasonName"
                      item-value="reasonId"
                      label="Adjustment Reason"
                    />
                    <v-text-field v-model.number="adjustmentForm.quantity" label="Quantity" type="number" min="1" />
                    <v-text-field v-model.number="adjustmentForm.unitCost" label="Unit Cost" type="number" min="0" step="0.01" />
                    <v-text-field v-model="adjustmentForm.referenceNumber" label="Reference Number" />
                    <v-textarea v-model="adjustmentForm.notes" label="Notes" rows="3" />
                    <v-btn color="primary" block :loading="loading" @click="submitAdjustment">
                      Submit Adjustment
                    </v-btn>
                  </v-card-text>
                </v-card>
              </v-col>

              <v-col cols="12" lg="7">
                <v-card rounded="xl">
                  <v-card-title>Inventory Adjustments</v-card-title>
                  <v-card-text>
                    <v-table>
                      <thead>
                        <tr>
                          <th>Date</th>
                          <th>Product</th>
                          <th>Reason</th>
                          <th>Delta</th>
                          <th>Balance</th>
                        </tr>
                      </thead>
                      <tbody>
                        <tr v-for="adjustment in adjustments" :key="adjustment.inventoryAdjustmentId">
                          <td>{{ formatDate(adjustment.adjustedAtUtc) }}</td>
                          <td>{{ adjustment.productCode }} / {{ adjustment.productName }}</td>
                          <td>{{ adjustment.reasonName }}</td>
                          <td :class="adjustment.quantityDelta < 0 ? 'text-error' : 'text-success'">
                            {{ adjustment.quantityDelta }}
                          </td>
                          <td>{{ adjustment.balanceAfterAdjustment }}</td>
                        </tr>
                      </tbody>
                    </v-table>
                  </v-card-text>
                </v-card>
              </v-col>
            </v-row>
          </template>
        </v-container>

        <v-dialog v-model="productDialog.open" max-width="640">
          <v-card>
            <v-card-title>{{ productDialog.isEdit ? 'Edit Product' : 'Create Product' }}</v-card-title>
            <v-card-text>
              <v-text-field v-model="productDialog.form.productCode" label="Product Code" />
              <v-text-field v-model="productDialog.form.productName" label="Product Name" />
              <v-select
                v-model="productDialog.form.supplierId"
                :items="suppliers"
                item-title="supplierName"
                item-value="supplierId"
                label="Supplier"
              />
              <v-text-field v-model.number="productDialog.form.unitPrice" label="Unit Price" type="number" min="0" step="0.01" />
              <v-switch v-model="productDialog.form.isActive" label="Active" inset color="primary" />
            </v-card-text>
            <v-card-actions>
              <v-spacer />
              <v-btn variant="text" @click="productDialog.open = false">Cancel</v-btn>
              <v-btn color="primary" :loading="loading" @click="saveProduct">Save</v-btn>
            </v-card-actions>
          </v-card>
        </v-dialog>

        <v-dialog v-model="warehouseDialog.open" max-width="640">
          <v-card>
            <v-card-title>{{ warehouseDialog.isEdit ? 'Edit Warehouse' : 'Create Warehouse' }}</v-card-title>
            <v-card-text>
              <v-text-field v-model="warehouseDialog.form.warehouseCode" label="Warehouse Code" />
              <v-text-field v-model="warehouseDialog.form.warehouseName" label="Warehouse Name" />
              <v-text-field v-model="warehouseDialog.form.address" label="Address" />
              <v-switch v-model="warehouseDialog.form.isActive" label="Active" inset color="primary" />
            </v-card-text>
            <v-card-actions>
              <v-spacer />
              <v-btn variant="text" @click="warehouseDialog.open = false">Cancel</v-btn>
              <v-btn color="primary" :loading="loading" @click="saveWarehouse">Save</v-btn>
            </v-card-actions>
          </v-card>
        </v-dialog>

        <v-dialog v-model="supplierDialog.open" max-width="640">
          <v-card>
            <v-card-title>{{ supplierDialog.isEdit ? 'Edit Supplier' : 'Create Supplier' }}</v-card-title>
            <v-card-text>
              <v-text-field v-model="supplierDialog.form.supplierCode" label="Supplier Code" />
              <v-text-field v-model="supplierDialog.form.supplierName" label="Supplier Name" />
              <v-text-field v-model="supplierDialog.form.contactName" label="Contact Name" />
              <v-text-field v-model="supplierDialog.form.phoneNumber" label="Phone Number" />
            </v-card-text>
            <v-card-actions>
              <v-spacer />
              <v-btn variant="text" @click="supplierDialog.open = false">Cancel</v-btn>
              <v-btn color="primary" :loading="loading" @click="saveSupplier">Save</v-btn>
            </v-card-actions>
          </v-card>
        </v-dialog>

        <v-dialog v-model="orderReasonDialog.open" max-width="640">
          <v-card>
            <v-card-title>{{ orderReasonDialog.isEdit ? 'Edit Order Reason' : 'Create Order Reason' }}</v-card-title>
            <v-card-text>
              <v-text-field v-model="orderReasonDialog.form.reasonCode" label="Reason Code" />
              <v-text-field v-model="orderReasonDialog.form.reasonName" label="Reason Name" />
              <v-text-field v-model.number="orderReasonDialog.form.sortOrder" label="Sort Order" type="number" min="0" />
            </v-card-text>
            <v-card-actions>
              <v-spacer />
              <v-btn variant="text" @click="orderReasonDialog.open = false">Cancel</v-btn>
              <v-btn color="primary" :loading="loading" @click="saveOrderReason">Save</v-btn>
            </v-card-actions>
          </v-card>
        </v-dialog>

        <v-dialog v-model="inventoryReasonDialog.open" max-width="640">
          <v-card>
            <v-card-title>{{ inventoryReasonDialog.isEdit ? 'Edit Inventory Reason' : 'Create Inventory Reason' }}</v-card-title>
            <v-card-text>
              <v-text-field v-model="inventoryReasonDialog.form.reasonCode" label="Reason Code" />
              <v-text-field v-model="inventoryReasonDialog.form.reasonName" label="Reason Name" />
              <v-select
                v-model="inventoryReasonDialog.form.adjustmentType"
                :items="adjustmentTypeOptions"
                label="Adjustment Type"
              />
              <v-text-field v-model.number="inventoryReasonDialog.form.sortOrder" label="Sort Order" type="number" min="0" />
            </v-card-text>
            <v-card-actions>
              <v-spacer />
              <v-btn variant="text" @click="inventoryReasonDialog.open = false">Cancel</v-btn>
              <v-btn color="primary" :loading="loading" @click="saveInventoryReason">Save</v-btn>
            </v-card-actions>
          </v-card>
        </v-dialog>
      </v-main>
    </template>
  </v-app>
</template>
