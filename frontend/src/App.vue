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
  lines: [
    { productId: '', quantity: 1 },
  ],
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
  { label: 'Orders', value: orders.value.length, icon: 'mdi-file-document-outline' },
  { label: 'Adjustments', value: adjustments.value.length, icon: 'mdi-swap-vertical' },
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
    setSuccess('OTP を発行しました。開発用コードをそのまま確認画面へ反映しています。')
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
              <v-card-title>Products</v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Supplier</th>
                      <th>Unit Price</th>
                      <th>Status</th>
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
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'warehouses'">
            <v-card rounded="xl">
              <v-card-title>Warehouses</v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Address</th>
                      <th>Status</th>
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
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'suppliers'">
            <v-card rounded="xl">
              <v-card-title>Suppliers</v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Contact</th>
                      <th>Phone</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="supplier in suppliers" :key="supplier.supplierId">
                      <td>{{ supplier.supplierCode }}</td>
                      <td>{{ supplier.supplierName }}</td>
                      <td>{{ supplier.contactName }}</td>
                      <td>{{ supplier.phoneNumber }}</td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'orderReasons'">
            <v-card rounded="xl">
              <v-card-title>Order Reasons</v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Sort</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="reason in orderReasons" :key="reason.reasonId">
                      <td>{{ reason.reasonCode }}</td>
                      <td>{{ reason.reasonName }}</td>
                      <td>{{ reason.sortOrder }}</td>
                    </tr>
                  </tbody>
                </v-table>
              </v-card-text>
            </v-card>
          </template>

          <template v-else-if="activeView === 'inventoryReasons'">
            <v-card rounded="xl">
              <v-card-title>Inventory Adjustment Reasons</v-card-title>
              <v-card-text>
                <v-table>
                  <thead>
                    <tr>
                      <th>Code</th>
                      <th>Name</th>
                      <th>Type</th>
                      <th>Sort</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="reason in inventoryReasons" :key="reason.reasonId">
                      <td>{{ reason.reasonCode }}</td>
                      <td>{{ reason.reasonName }}</td>
                      <td>{{ reason.adjustmentType }}</td>
                      <td>{{ reason.sortOrder }}</td>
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
      </v-main>
    </template>
  </v-app>
</template>
