// @ts-check
import withNuxt from './.nuxt/eslint.config.mjs'

export default withNuxt({
  rules: {
    // 0 = 关闭规则， 1 = 警告， 2 = 报错
    'vue/first-attribute-linebreak': 'off',

    // 或者放宽限制：允许单行写多个属性，但多行时必须换行
    // 'vue/max-attributes-per-line': ['error', {
    //   "singleline": { "max": 5 },      
    //   "multiline": { "max": 1 }
    // }]
  }
})
