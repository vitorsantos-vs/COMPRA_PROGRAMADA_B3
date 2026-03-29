# Etapa 1: Compilar o Angular
FROM node:18-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm install
COPY . .
RUN npm run build --configuration=production

# Etapa 2: Servir com Nginx
FROM nginx:alpine
# IMPORTANTE: Troque 'nome-do-seu-projeto' pelo nome real da pasta que é gerada dentro da sua pasta 'dist' quando você roda ng build
COPY --from=build /app/dist/nome-do-seu-projeto/browser /usr/share/nginx/html
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]